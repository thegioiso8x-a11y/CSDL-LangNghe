using ClosedXML.Excel;
using FluentAssertions;
using LangNghe.Application.Features.Aggregation.Services;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Tests.Integration;

[Trait("Category", "Integration")]
[Collection(SqlServerIntegrationCollection.Name)]
public class ReportExportIntegrationTests : SqlServerIntegrationTestBase
{
    private const string Period = "2098";

    public ReportExportIntegrationTests(SqlServerTestFixture fixture) : base(fixture)
    {
    }

    private sealed record ExportSeed(
        Region Province1,
        Region Province2,
        Region Commune1,
        CraftVillage Village1,
        CraftVillage Village2,
        CraftVillage Village3);

    private async Task<ExportSeed> SeedAsync()
    {
        var p1 = new Region { RegionCode = SqlServerTestFixture.UniqueCode("EXP"), Name = "Tỉnh Export 1", LevelType = 1, IsActive = true };
        var p2 = new Region { RegionCode = SqlServerTestFixture.UniqueCode("EXP"), Name = "Tỉnh Export 2", LevelType = 1, IsActive = true };
        Db.Regions.AddRange(p1, p2);
        await Db.SaveChangesAsync();

        var c1 = new Region { RegionCode = SqlServerTestFixture.UniqueCode("EXC"), Name = "Xã Export 1", LevelType = 2, ParentId = p1.Id, IsActive = true };
        var c2 = new Region { RegionCode = SqlServerTestFixture.UniqueCode("EXC"), Name = "Xã Export 2", LevelType = 2, ParentId = p1.Id, IsActive = true };
        var c3 = new Region { RegionCode = SqlServerTestFixture.UniqueCode("EXC"), Name = "Xã Export 3", LevelType = 2, ParentId = p2.Id, IsActive = true };
        Db.Regions.AddRange(c1, c2, c3);
        await Db.SaveChangesAsync();

        var v1 = new CraftVillage { VillageCode = NewVillageCode(), Name = "Làng Export 1", RegionId = c1.Id };
        var v2 = new CraftVillage { VillageCode = NewVillageCode(), Name = "Làng Export 2", RegionId = c2.Id };
        var v3 = new CraftVillage { VillageCode = NewVillageCode(), Name = "Làng Export 3", RegionId = c3.Id };
        Db.CraftVillages.AddRange(v1, v2, v3);
        await Db.SaveChangesAsync();

        Db.VillagePeriodicMetrics.AddRange(
            Metric(v1.Id, c1.Id, p1.Id, 100m, 10),
            Metric(v2.Id, c2.Id, p1.Id, 200m, 20),
            Metric(v3.Id, c3.Id, p2.Id, 300m, 30));
        await Db.SaveChangesAsync();

        Db.VillageTimeSeries.AddRange(
            new VillageTimeSeries
            {
                RegionId = 0,
                RegionLevel = 0,
                Period = Period,
                PeriodType = 1,
                TotalVillages = 3,
                TotalLabor = 60,
                TotalRevenue = 600m,
                LastUpdated = DateTime.UtcNow,
                CalculatedBy = "IntegrationTest",
            },
            new VillageTimeSeries
            {
                RegionId = p1.Id,
                RegionLevel = 1,
                Period = Period,
                PeriodType = 1,
                TotalVillages = 2,
                TotalLabor = 30,
                TotalRevenue = 300m,
                LastUpdated = DateTime.UtcNow,
                CalculatedBy = "IntegrationTest",
            },
            new VillageTimeSeries
            {
                RegionId = p2.Id,
                RegionLevel = 1,
                Period = Period,
                PeriodType = 1,
                TotalVillages = 1,
                TotalLabor = 30,
                TotalRevenue = 300m,
                LastUpdated = DateTime.UtcNow,
                CalculatedBy = "IntegrationTest",
            },
            new VillageTimeSeries
            {
                RegionId = c1.Id,
                RegionLevel = 2,
                ParentRegionId = p1.Id,
                Period = Period,
                PeriodType = 1,
                TotalVillages = 1,
                TotalLabor = 10,
                TotalRevenue = 100m,
                LastUpdated = DateTime.UtcNow,
                CalculatedBy = "IntegrationTest",
            });
        await Db.SaveChangesAsync();

        return new ExportSeed(p1, p2, c1, v1, v2, v3);
    }

    private static VillagePeriodicMetric Metric(int villageId, int communeId, int provinceId, decimal revenue, int labor)
        => new()
        {
            CraftVillageId = villageId,
            CommuneId = communeId,
            ProvinceId = provinceId,
            ReportPeriod = Period,
            PeriodType = 1,
            Revenue = revenue,
            TotalLabor = labor,
            HouseholdCount = 1,
            ActiveMonths = 12,
            ImportedAt = DateTime.UtcNow,
        };

    private ExportService CreateService(byte dataScope, int? regionId)
    {
        Actor.DataScope = dataScope;
        Actor.RegionId = regionId;
        return new ExportService(Db, Actor);
    }

    private static XLWorkbook OpenWorkbook(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        return new XLWorkbook(stream);
    }

    [IntegrationFact]
    public async Task Summary_export_for_tw_uses_national_rollup()
    {
        await SeedAsync();
        var service = CreateService(dataScope: 1, regionId: null);

        var bytes = await service.ExportSummaryAsync(Period, 1, 0, CancellationToken.None);

        using var workbook = OpenWorkbook(bytes);
        var sheet = workbook.Worksheet("Đầu ra tổng");
        sheet.Should().NotBeNull();
        sheet.Cell(2, 1).GetString().Should().Contain("Toàn quốc");
        sheet.Cell(6, 4).GetDouble().Should().Be(3);
    }

    [IntegrationFact]
    public async Task Summary_export_for_province_only_contains_own_province()
    {
        var seed = await SeedAsync();
        var service = CreateService(dataScope: 2, regionId: seed.Province1.Id);

        var bytes = await service.ExportSummaryAsync(Period, 1, 0, CancellationToken.None);

        using var workbook = OpenWorkbook(bytes);
        var sheet = workbook.Worksheet("Đầu ra tổng");
        sheet.Cell(2, 1).GetString().Should().Contain("Tỉnh Export 1");
        sheet.Cell(6, 4).GetDouble().Should().Be(2);
    }

    [IntegrationFact]
    public async Task Summary_export_for_commune_only_contains_own_commune()
    {
        var seed = await SeedAsync();
        var service = CreateService(dataScope: 3, regionId: seed.Commune1.Id);

        var bytes = await service.ExportSummaryAsync(Period, 1, 0, CancellationToken.None);

        using var workbook = OpenWorkbook(bytes);
        var sheet = workbook.Worksheet("Đầu ra tổng");
        sheet.Cell(6, 4).GetDouble().Should().Be(1);
    }

    [IntegrationFact]
    public async Task Summary_export_outside_scope_is_forbidden()
    {
        var seed = await SeedAsync();
        var service = CreateService(dataScope: 2, regionId: seed.Province1.Id);

        var act = () => service.ExportSummaryAsync(Period, 1, seed.Province2.Id, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [IntegrationFact]
    public async Task Detail_export_for_province_returns_only_metrics_of_that_province()
    {
        var seed = await SeedAsync();
        var service = CreateService(dataScope: 2, regionId: seed.Province1.Id);

        var bytes = await service.ExportDetailAsync(Period, 1, 0, CancellationToken.None);

        using var workbook = OpenWorkbook(bytes);
        var sheet = workbook.Worksheet("Đầu ra chi tiết 2");
        sheet.Should().NotBeNull();

        var dataRows = sheet.LastRowUsed()!.RowNumber() - 5;
        dataRows.Should().Be(2);

        var codes = Enumerable.Range(6, 2).Select(r => sheet.Cell(r, 2).GetString()).ToHashSet();
        codes.Should().BeEquivalentTo(new[] { seed.Village1.VillageCode, seed.Village2.VillageCode });

        var revenues = Enumerable.Range(6, 2).Select(r => sheet.Cell(r, 22).GetDouble()).OrderBy(x => x).ToList();
        revenues.Should().Equal(100d, 200d);
    }

    [IntegrationFact]
    public async Task Detail_export_for_commune_returns_single_metric_and_matches_db()
    {
        var seed = await SeedAsync();
        var service = CreateService(dataScope: 3, regionId: seed.Commune1.Id);

        var bytes = await service.ExportDetailAsync(Period, 1, 0, CancellationToken.None);

        using var workbook = OpenWorkbook(bytes);
        var sheet = workbook.Worksheet("Đầu ra chi tiết 2");
        (sheet.LastRowUsed()!.RowNumber() - 5).Should().Be(1);
        sheet.Cell(6, 2).GetString().Should().Be(seed.Village1.VillageCode);
        sheet.Cell(6, 22).GetDouble().Should().Be(100d);

        var dbRevenue = await Db.VillagePeriodicMetrics.AsNoTracking()
            .Where(m => m.CraftVillageId == seed.Village1.Id && m.ReportPeriod == Period)
            .Select(m => m.Revenue)
            .SingleAsync();
        dbRevenue.Should().Be(100m);
    }

    [IntegrationFact]
    public async Task Detail_export_outside_scope_is_forbidden()
    {
        var seed = await SeedAsync();
        var service = CreateService(dataScope: 3, regionId: seed.Commune1.Id);

        var act = () => service.ExportDetailAsync(Period, 1, seed.Province1.Id, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [IntegrationFact]
    public async Task Detail_export_for_tw_returns_all_metrics()
    {
        await SeedAsync();
        var service = CreateService(dataScope: 1, regionId: null);

        var bytes = await service.ExportDetailAsync(Period, 1, 0, CancellationToken.None);

        using var workbook = OpenWorkbook(bytes);
        var sheet = workbook.Worksheet("Đầu ra chi tiết 2");
        (sheet.LastRowUsed()!.RowNumber() - 5).Should().Be(3);
    }
}
