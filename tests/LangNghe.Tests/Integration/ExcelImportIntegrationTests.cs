using System.Security.Cryptography;
using ClosedXML.Excel;
using FluentAssertions;
using LangNghe.Application.Features.Aggregation.Services;
using LangNghe.Application.Features.Import.Constants;
using LangNghe.Application.Features.Import.Services;
using LangNghe.Application.Features.Village.Services;
using LangNghe.Domain.Entities;
using LangNghe.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using LangNghe.Application.Features.Import.Dtos;

namespace LangNghe.Tests.Integration;

[Trait("Category", "Integration")]
[Collection(SqlServerIntegrationCollection.Name)]
public class ExcelImportIntegrationTests : SqlServerIntegrationTestBase
{
    public ExcelImportIntegrationTests(SqlServerTestFixture fixture) : base(fixture)
    {
    }

    private sealed record Catalog(
        Region Province,
        Region Commune,
        Classification Classification,
        VillageType VillageType,
        IndustryGroup IndustryGroup,
        User OperatorUser);

    private async Task<Catalog> SeedCatalogAsync()
    {
        var province = new Region { RegionCode = SqlServerTestFixture.UniqueCode("ITP"), Name = "Tỉnh Import", LevelType = 1, IsActive = true };
        Db.Regions.Add(province);
        await Db.SaveChangesAsync();

        var commune = new Region { RegionCode = SqlServerTestFixture.UniqueCode("ITC"), Name = "Xã Import", LevelType = 2, ParentId = province.Id, IsActive = true };
        Db.Regions.Add(commune);

        var classification = new Classification
        {
            Code = SqlServerTestFixture.UniqueCode("ICL", 6),
            Name = "Phân loại IT",
            SortOrder = 1,
        };
        var villageType = new VillageType
        {
            Code = SqlServerTestFixture.UniqueCode("IVT", 6),
            Name = "Loại hình IT",
            IsActive = true,
        };
        var industryGroup = new IndustryGroup
        {
            Code = SqlServerTestFixture.UniqueCode("IIG", 6),
            Name = "Nhóm ngành IT",
            IsActive = true,
        };
        Db.Classifications.Add(classification);
        Db.VillageTypes.Add(villageType);
        Db.IndustryGroups.Add(industryGroup);

        var user = new User
        {
            Username = SqlServerTestFixture.UniqueCode("it_imp_"),
            PasswordHash = "x",
            DataScope = 1,
            IsActive = true,
        };
        Db.Users.Add(user);

        await Db.SaveChangesAsync();

        Actor.UserId = user.Id;
        Actor.DataScope = 1;
        Actor.RegionId = null;

        return new Catalog(province, commune, classification, villageType, industryGroup, user);
    }

    private async Task<byte[]> BuildWorkbookAsync(string templateCode, params Dictionary<string, string?>[] rows)
    {
        var templateService = new ExcelTemplateService(Db, Actor);
        var configs = await templateService.GetTemplateConfigsAsync(templateCode, CancellationToken.None);
        configs.Should().NotBeEmpty($"DB test phải có cấu hình template {templateCode}");

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Dữ liệu");

        for (var column = 0; column < configs.Count; column++)
            sheet.Cell(1, column + 1).Value = configs[column].ExcelColumnHeader;

        for (var rowIndex = 0; rowIndex < rows.Length; rowIndex++)
        {
            for (var column = 0; column < configs.Count; column++)
            {
                rows[rowIndex].TryGetValue(configs[column].FieldName, out var value);
                sheet.Cell(rowIndex + 2, column + 1).Value = value ?? string.Empty;
            }
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private ExcelImportService CreateImportService()
        => new(
            new ExcelTemplateService(Db, Actor),
            Db,
            Actor,
            new VillageOwnershipService(Actor, Db),
            new VillageIdentifierGenerator(Db),
            NullLogger<ExcelImportService>.Instance);

    private static Dictionary<string, string?> V1Row(Catalog catalog, string villageCode, string? classificationCode = null)
        => new()
        {
            ["VillageCode"] = villageCode,
            ["Name"] = "Làng Import " + villageCode,
            ["RegionId"] = catalog.Commune.RegionCode,
            ["RecognitionDate"] = "2020-01-15",
            ["RecognitionDecision"] = "QĐ-IT/2020",
            ["ClassificationId"] = classificationCode ?? catalog.Classification.Code,
            ["VillageTypeId"] = catalog.VillageType.Code,
            ["IndustryGroupId"] = catalog.IndustryGroup.Code,
            ["Address"] = "Thôn IT",
            ["NeedRestoration"] = "FALSE",
            ["Status"] = "1",
        };

    [IntegrationFact]
    public async Task Import_v1_minimal_persists_village_and_history()
    {
        var catalog = await SeedCatalogAsync();
        var villageCode = NewVillageCode();
        var bytes = await BuildWorkbookAsync(ImportTemplateCode.V1_MINIMAL, V1Row(catalog, villageCode));

        var result = await CreateImportService().ImportAsync(
            new MemoryStream(bytes), "it-import.xlsx", bytes.Length,
            ImportTemplateCode.V1_MINIMAL, ImportMode.MERGE, CancellationToken.None);

        result.Status.Should().Be(ImportStatus.Completed);
        result.SuccessRows.Should().Be(1);
        result.ErrorRows.Should().Be(0);

        var village = await Db.CraftVillages.AsNoTracking().SingleAsync(v => v.VillageCode == villageCode);
        village.RegionId.Should().Be(catalog.Commune.Id);
        village.ClassificationId.Should().Be(catalog.Classification.Id);
        village.VillageTypeId.Should().Be(catalog.VillageType.Id);
        village.IndustryGroupId.Should().Be(catalog.IndustryGroup.Id);

        var history = await Db.ImportHistories.AsNoTracking().SingleAsync(h => h.Id == result.BatchId);
        history.Status.Should().Be(ImportStatus.Completed);
        history.TotalRows.Should().Be(1);
        history.SuccessRows.Should().Be(1);
        history.StartedAt.Should().NotBe(default);
    }

    [IntegrationFact]
    public async Task Import_history_stores_sha256_file_hash()
    {
        var catalog = await SeedCatalogAsync();
        var villageCode = NewVillageCode();
        var bytes = await BuildWorkbookAsync(ImportTemplateCode.V1_MINIMAL, V1Row(catalog, villageCode));

        var result = await CreateImportService().ImportAsync(
            new MemoryStream(bytes), "it-hash.xlsx", bytes.Length,
            ImportTemplateCode.V1_MINIMAL, ImportMode.INSERT_ONLY, CancellationToken.None);

        var expectedHash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var history = await Db.ImportHistories.AsNoTracking().SingleAsync(h => h.Id == result.BatchId);
        history.FileHash.Should().Be(expectedHash);
    }

    [IntegrationFact]
    public async Task Import_monthly_upserts_metric_without_duplicate()
    {
        var catalog = await SeedCatalogAsync();
        var village = new CraftVillage
        {
            VillageCode = NewVillageCode(),
            Name = "Làng Monthly IT",
            RegionId = catalog.Commune.Id,
        };
        Db.CraftVillages.Add(village);
        await Db.SaveChangesAsync();

        Dictionary<string, string?> Row(string revenue) => new()
        {
            ["VillageCode"] = village.VillageCode,
            ["ReportPeriod"] = "2097-01",
            ["Revenue"] = revenue,
            ["TotalLabor"] = "12",
            ["HouseholdCount"] = "6",
            ["Output"] = "100",
            ["GrowthRate"] = "5",
        };

        var importService = CreateImportService();
        var firstBytes = await BuildWorkbookAsync(ImportTemplateCode.MONTHLY, Row("1000000"));
        var first = await importService.ImportAsync(
            new MemoryStream(firstBytes), "monthly-1.xlsx", firstBytes.Length,
            ImportTemplateCode.MONTHLY, ImportMode.MERGE, CancellationToken.None);
        first.Status.Should().Be(ImportStatus.Completed);

        var secondBytes = await BuildWorkbookAsync(ImportTemplateCode.MONTHLY, Row("2500000"));
        var second = await importService.ImportAsync(
            new MemoryStream(secondBytes), "monthly-2.xlsx", secondBytes.Length,
            ImportTemplateCode.MONTHLY, ImportMode.MERGE, CancellationToken.None);
        second.Status.Should().Be(ImportStatus.Completed);

        var metrics = await Db.VillagePeriodicMetrics.AsNoTracking()
            .Where(m => m.CraftVillageId == village.Id && m.ReportPeriod == "2097-01")
            .ToListAsync();

        metrics.Should().ContainSingle();
        metrics[0].Revenue.Should().Be(2_500_000m);
        metrics[0].CommuneId.Should().Be(catalog.Commune.Id);
        metrics[0].ProvinceId.Should().Be(catalog.Province.Id);
    }

    [IntegrationFact]
    public async Task Import_over_ten_percent_errors_rolls_back_and_records_failed_history()
    {
        var catalog = await SeedCatalogAsync();
        var validCodes = Enumerable.Range(1, 9).Select(_ => NewVillageCode()).ToList();

        var rows = validCodes
            .Select(code => V1Row(catalog, code))
            .Concat(new[]
            {
                V1Row(catalog, NewVillageCode(), classificationCode: "KHONG_TON_TAI_A"),
                V1Row(catalog, NewVillageCode(), classificationCode: "KHONG_TON_TAI_B"),
            })
            .ToArray();

        var bytes = await BuildWorkbookAsync(ImportTemplateCode.V1_MINIMAL, rows);
        var result = await CreateImportService().ImportAsync(
            new MemoryStream(bytes), "it-over-threshold.xlsx", bytes.Length,
            ImportTemplateCode.V1_MINIMAL, ImportMode.MERGE, CancellationToken.None);

        result.Status.Should().Be(ImportStatus.Failed);
        result.ErrorRows.Should().Be(2);

        // Không có làng nghề nào trong file được ghi (rollback theo transaction của SaveChanges).
        var persisted = await Db.CraftVillages.AsNoTracking()
            .Where(v => validCodes.Contains(v.VillageCode))
            .CountAsync();
        persisted.Should().Be(0);

        var history = await Db.ImportHistories.AsNoTracking().SingleAsync(h => h.Id == result.BatchId);
        history.Status.Should().Be(ImportStatus.Failed);
        history.ErrorRows.Should().Be(2);

        var errorLogs = await Db.ImportErrorLogs.AsNoTracking()
            .Where(e => e.ImportBatchId == result.BatchId && e.ErrorCode == "INVALID_FK")
            .CountAsync();
        errorLogs.Should().Be(2);
    }

    [IntegrationFact]
    public async Task Agg_rebuild_rolls_metrics_up_to_aggregate_tables()
    {
        var catalog = await SeedCatalogAsync();

        var villageA = new CraftVillage
        {
            VillageCode = NewVillageCode(),
            Name = "Làng Agg A",
            RegionId = catalog.Commune.Id,
            IndustryGroupId = catalog.IndustryGroup.Id,
            VillageTypeId = catalog.VillageType.Id,
        };
        var villageB = new CraftVillage
        {
            VillageCode = NewVillageCode(),
            Name = "Làng Agg B",
            RegionId = catalog.Commune.Id,
            IndustryGroupId = catalog.IndustryGroup.Id,
            VillageTypeId = catalog.VillageType.Id,
        };
        Db.CraftVillages.AddRange(villageA, villageB);
        await Db.SaveChangesAsync();

        Db.VillagePeriodicMetrics.AddRange(
            new VillagePeriodicMetric
            {
                CraftVillageId = villageA.Id,
                CommuneId = catalog.Commune.Id,
                ProvinceId = catalog.Province.Id,
                ReportPeriod = "2099",
                PeriodType = 1,
                Revenue = 100m,
                TotalLabor = 10,
                HouseholdCount = 1,
                ActiveMonths = 12,
                ImportedAt = DateTime.UtcNow,
            },
            new VillagePeriodicMetric
            {
                CraftVillageId = villageB.Id,
                CommuneId = catalog.Commune.Id,
                ProvinceId = catalog.Province.Id,
                ReportPeriod = "2099",
                PeriodType = 1,
                Revenue = 200m,
                TotalLabor = 20,
                HouseholdCount = 2,
                ActiveMonths = 12,
                ImportedAt = DateTime.UtcNow,
            });
        await Db.SaveChangesAsync();

        var service = new AggRebuildService(Db, new StubDashboardCacheService());
        await service.RebuildAllAsync("2099", 1, CancellationToken.None);

        var provinceAgg = await Db.VillageTimeSeries.AsNoTracking()
            .SingleAsync(x => x.RegionId == catalog.Province.Id && x.Period == "2099" && x.PeriodType == 1);
        provinceAgg.RegionLevel.Should().Be(1);
        provinceAgg.TotalVillages.Should().Be(2);
        provinceAgg.TotalLabor.Should().Be(30);
        provinceAgg.TotalRevenue.Should().Be(300m);

        var communeAgg = await Db.VillageTimeSeries.AsNoTracking()
            .SingleAsync(x => x.RegionId == catalog.Commune.Id && x.Period == "2099" && x.PeriodType == 1);
        communeAgg.RegionLevel.Should().Be(2);
        communeAgg.ParentRegionId.Should().Be(catalog.Province.Id);
        communeAgg.TotalVillages.Should().Be(2);

        (await Db.IndustryGroupAggregates.AsNoTracking()
            .CountAsync(x => x.RegionId == catalog.Province.Id && x.Period == "2099" && x.PeriodType == 1))
            .Should().BeGreaterThan(0);

        (await Db.VillageTypeAggregates.AsNoTracking()
            .CountAsync(x => x.RegionId == catalog.Province.Id && x.Period == "2099" && x.PeriodType == 1))
            .Should().BeGreaterThan(0);
    }
}
