using ClosedXML.Excel;
using FluentAssertions;
using LangNghe.Application.Features.Import.Services;
using LangNghe.Application.Features.Village.Services;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace LangNghe.Tests.Import;

public class MonthlyImportTests
{
    private const string MonthlyCode = "MONTHLY";

    private static Dictionary<string, string?> MonthlyRow(
        string villageCode = "019901",
        string reportPeriod = "2024-01",
        string revenue = "1500000000",
        string totalLabor = "120",
        string householdCount = "40",
        string output = "1000",
        string growthRate = "5")
        => new()
        {
            ["VillageCode"] = villageCode,
            ["ReportPeriod"] = reportPeriod,
            ["Revenue"] = revenue,
            ["TotalLabor"] = totalLabor,
            ["HouseholdCount"] = householdCount,
            ["Output"] = output,
            ["GrowthRate"] = growthRate,
        };

    private static async Task<MemoryStream> BuildWorkbookAsync(
        ExcelTemplateService templateService,
        params Dictionary<string, string?>[] rows)
    {
        var configs = await templateService.GetTemplateConfigsAsync(MonthlyCode, CancellationToken.None);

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

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }

    private static (
        ExcelTemplateService TemplateService,
        ExcelImportService ImportService,
        FakeCurrentUserService User,
        SpyVillageOwnershipService Ownership) CreateServices(
        LangNghe.Infrastructure.Persistence.LangNgheDbContext db)
    {
        var user = new FakeCurrentUserService { DataScope = 1 };
        var ownership = new SpyVillageOwnershipService();
        var templateService = new ExcelTemplateService(db, user);
        var importService = new ExcelImportService(
            templateService,
            db,
            user,
            ownership,
            new VillageIdentifierGenerator(db),
            NullLogger<ExcelImportService>.Instance);
        return (templateService, importService, user, ownership);
    }

    private static async Task<LangNghe.Application.Features.Import.Dtos.ImportResultDto> ImportAsync(
        ExcelTemplateService templateService,
        ExcelImportService importService,
        params Dictionary<string, string?>[] rows)
    {
        using var stream = await BuildWorkbookAsync(templateService, rows);
        return await importService.ImportAsync(stream, "monthly.xlsx", stream.Length, MonthlyCode, "MERGE", CancellationToken.None);
    }

    private static LangNghe.Infrastructure.Persistence.LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);
        TestData.SeedCatalogs(db);
        TestData.SeedMonthlyImportConfigs(db);
        return db;
    }

    [Fact]
    public async Task Monthly_creates_metric_when_period_does_not_exist()
    {
        using var db = CreateDb();
        var (templateService, importService, _, ownership) = CreateServices(db);

        var result = await ImportAsync(templateService, importService, MonthlyRow());

        result.Status.Should().Be(1);
        result.SuccessRows.Should().Be(1);
        ownership.VillageAccessCalls.Should().Contain(TestData.Village1Id);

        var metric = db.VillagePeriodicMetrics.Single(m =>
            m.CraftVillageId == TestData.Village1Id && m.ReportPeriod == "2024-01");
        metric.CommuneId.Should().Be(TestData.Commune1Id);
        metric.ProvinceId.Should().Be(TestData.Province1Id);
        metric.PeriodType.Should().Be(4); // YYYY-MM -> Tháng
        metric.Revenue.Should().Be(1_500_000_000m);
        metric.TotalLabor.Should().Be(120);
        metric.HouseholdCount.Should().Be(40);
        metric.Output.Should().Be(1000m);
        metric.GrowthRate.Should().Be(5m);
    }

    [Fact]
    public async Task Monthly_updates_existing_metric_without_creating_duplicate()
    {
        using var db = CreateDb();
        db.VillagePeriodicMetrics.Add(new VillagePeriodicMetric
        {
            Id = 900,
            CraftVillageId = TestData.Village1Id,
            CommuneId = TestData.Commune1Id,
            ProvinceId = TestData.Province1Id,
            ReportPeriod = "2024-02",
            PeriodType = 4,
            Revenue = 1m,
            TotalLabor = 1,
            HouseholdCount = 1,
        });
        db.SaveChanges();
        var (templateService, importService, _, _) = CreateServices(db);

        var result = await ImportAsync(
            templateService,
            importService,
            MonthlyRow(reportPeriod: "2024-02", revenue: "999000000"));

        result.Status.Should().Be(1);
        db.VillagePeriodicMetrics.Count(m => m.ReportPeriod == "2024-02").Should().Be(1);
        db.VillagePeriodicMetrics.Single(m => m.Id == 900).Revenue.Should().Be(999_000_000m);
    }

    [Fact]
    public async Task Monthly_with_unknown_village_is_rejected()
    {
        using var db = CreateDb();
        var (templateService, importService, _, _) = CreateServices(db);

        var result = await ImportAsync(
            templateService,
            importService,
            MonthlyRow(villageCode: "019999"));

        result.Status.Should().Be(2);
        db.ImportErrorLogs.Should().Contain(e => e.ErrorMessage.Contains("Không tìm thấy làng nghề"));
        db.VillagePeriodicMetrics.Should().BeEmpty();
    }

    [Fact]
    public async Task Monthly_duplicate_village_period_in_file_marks_second_row_invalid()
    {
        using var db = CreateDb();
        var (templateService, importService, _, _) = CreateServices(db);

        var result = await ImportAsync(
            templateService,
            importService,
            MonthlyRow(reportPeriod: "2024-03"),
            MonthlyRow(reportPeriod: "2024-03"));

        result.ErrorRows.Should().Be(1);
        db.ImportErrorLogs.Should().Contain(e => e.ErrorMessage.Contains("Trùng kỳ báo cáo"));
    }

    [Fact]
    public async Task Monthly_is_rejected_when_ownership_denied()
    {
        using var db = CreateDb();
        var (templateService, importService, _, ownership) = CreateServices(db);
        ownership.DenyVillageAccessWhen = id => id == TestData.Village1Id;

        var result = await ImportAsync(templateService, importService, MonthlyRow());

        result.Status.Should().Be(2);
        db.ImportErrorLogs.Should().Contain(e => e.ErrorCode == "FORBIDDEN");
        db.VillagePeriodicMetrics.Should().BeEmpty();
    }

    [Fact]
    public async Task Monthly_empty_file_is_reported_as_failed_and_writes_no_metric()
    {
        using var db = CreateDb();
        var (templateService, importService, _, _) = CreateServices(db);

        using var stream = await BuildWorkbookAsync(templateService);
        var result = await importService.ImportAsync(
            stream, "empty.xlsx", stream.Length, MonthlyCode, "MERGE", CancellationToken.None);

        result.Status.Should().Be(2);
        result.TotalRows.Should().Be(0);
        result.Message.Should().Contain("không có dữ liệu hợp lệ");
        db.VillagePeriodicMetrics.Should().BeEmpty();
        db.ImportHistories.Single(h => h.Id == result.BatchId).Status.Should().Be(2);
    }

    [Fact]
    public async Task Monthly_row_of_village_outside_scope_is_rejected_by_real_ownership_check()
    {
        using var db = CreateDb();
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune2Id };
        var templateService = new ExcelTemplateService(db, user);
        var importService = new ExcelImportService(
            templateService,
            db,
            user,
            new LangNghe.Infrastructure.Services.VillageOwnershipService(user, db),
            new VillageIdentifierGenerator(db),
            NullLogger<ExcelImportService>.Instance);

        var result = await ImportAsync(templateService, importService, MonthlyRow(villageCode: "019901"));

        result.Status.Should().Be(2);
        db.ImportErrorLogs.Should().Contain(e => e.ErrorCode == "FORBIDDEN");
        db.VillagePeriodicMetrics.Should().BeEmpty();
    }
}
