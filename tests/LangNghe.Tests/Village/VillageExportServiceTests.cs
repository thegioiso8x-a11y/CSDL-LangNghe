using ClosedXML.Excel;
using FluentAssertions;
using LangNghe.Application.Features.Village.Dtos;
using LangNghe.Application.Features.Village.Queries;
using LangNghe.Application.Features.Village.Services;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Village;

/// <summary>
/// Xuất Excel danh sách làng nghề (/villages): không nhân bản dòng khi có nhiều sản phẩm/artisan/metric,
/// áp dụng đúng DataScope + bộ lọc giống màn hình danh sách, tổng hợp khớp chi tiết.
/// </summary>
public class VillageExportServiceTests
{
    private const int TraditionalTypeId = 2;

    private static LangNghe.Infrastructure.Persistence.LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);
        TestData.SeedCatalogs(db);

        db.VillageTypes.Add(new VillageType
        {
            Id = TraditionalTypeId,
            Code = "LNTT",
            Name = "Làng nghề truyền thống",
            IsTraditional = true,
            IsActive = true
        });

        var v1 = db.CraftVillages.Single(x => x.Id == TestData.Village1Id);
        v1.VillageCode = "010001";
        v1.ClassificationId = 1;
        v1.VillageTypeId = 1;
        v1.IndustryGroupId = 1;
        v1.Status = 1;
        v1.IsPublished = true;

        var v2 = db.CraftVillages.Single(x => x.Id == TestData.Village2Id);
        v2.VillageCode = "010002";
        v2.ClassificationId = 1;
        v2.VillageTypeId = TraditionalTypeId;
        v2.IndustryGroupId = 1;
        v2.Status = 0;
        v2.IsPublished = false;

        var v3 = db.CraftVillages.Single(x => x.Id == TestData.Village3Id);
        v3.VillageCode = "020001";
        v3.ClassificationId = 1;
        v3.VillageTypeId = TraditionalTypeId;
        v3.IndustryGroupId = 1;
        v3.Status = 2;
        v3.IsPublished = false;

        // Mỗi làng nhiều sản phẩm / nghệ nhân / metric nhiều kỳ để bắt lỗi JOIN nhân bản dòng.
        foreach (var villageId in new[] { TestData.Village1Id, TestData.Village2Id, TestData.Village3Id })
        {
            db.Products.AddRange(
                new Product { CraftVillageId = villageId, Name = "SP A" },
                new Product { CraftVillageId = villageId, Name = "SP B" });
            db.Artisans.AddRange(
                new Artisan { CraftVillageId = villageId, FullName = "NN A" },
                new Artisan { CraftVillageId = villageId, FullName = "NN B" });
            db.VillagePeriodicMetrics.AddRange(
                new VillagePeriodicMetric
                {
                    CraftVillageId = villageId,
                    CommuneId = TestData.Commune1Id,
                    ProvinceId = TestData.Province1Id,
                    ReportPeriod = "2024",
                    PeriodType = 1,
                    ImportedAt = DateTime.UtcNow
                },
                new VillagePeriodicMetric
                {
                    CraftVillageId = villageId,
                    CommuneId = TestData.Commune1Id,
                    ProvinceId = TestData.Province1Id,
                    ReportPeriod = "2025",
                    PeriodType = 1,
                    ImportedAt = DateTime.UtcNow
                });
        }

        db.SaveChanges();
        return db;
    }

    private static VillageExportService CreateService(
        LangNghe.Infrastructure.Persistence.LangNgheDbContext db,
        int? dataScope,
        int? regionId)
    {
        var user = new FakeCurrentUserService { UserId = 1, DataScope = dataScope, RegionId = regionId };
        return new VillageExportService(db, user);
    }

    private static XLWorkbook Open(byte[] bytes) => new(new MemoryStream(bytes));

    private static int DetailRowCount(IXLWorksheet sheet)
    {
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 3;
        return lastRow - 3;
    }

    [Fact]
    public async Task Detailed_export_does_not_duplicate_villages_when_children_exist()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: 1, regionId: null);

        var bytes = await service.ExportDetailedAsync(new VillageFilterDto(), CancellationToken.None);

        using var workbook = Open(bytes);
        var sheet = workbook.Worksheet("TH-LN-LNTT");
        DetailRowCount(sheet).Should().Be(3);

        var codes = Enumerable.Range(4, DetailRowCount(sheet))
            .Select(r => sheet.Cell(r, 2).GetString())
            .ToList();
        codes.Should().OnlyHaveUniqueItems();
        codes.Should().BeEquivalentTo(new[] { "010001", "010002", "020001" });

        // Cột mã giữ định dạng Text để không mất số 0 ở đầu.
        sheet.Column(2).Style.NumberFormat.Format.Should().Be("@");
        sheet.Column(6).Style.NumberFormat.Format.Should().Be("@");
        codes.Should().Contain("010001");
        sheet.Cell(4, 2).GetString().Should().StartWith("0").And.HaveLength(6);
    }

    public static IEnumerable<object?[]> FilterCases()
    {
        yield return new object?[] { "keyword-name", new VillageFilterDto { Keyword = "Làng Một" }, 1 };
        yield return new object?[] { "keyword-code", new VillageFilterDto { Keyword = "020001" }, 1 };
        yield return new object?[] { "province", new VillageFilterDto { ProvinceId = TestData.Province1Id }, 2 };
        yield return new object?[] { "commune", new VillageFilterDto { CommuneId = TestData.Commune1Id }, 1 };
        yield return new object?[] { "village-type", new VillageFilterDto { VillageTypeId = TraditionalTypeId }, 2 };
        yield return new object?[] { "industry-group", new VillageFilterDto { IndustryGroupId = 1 }, 3 };
        yield return new object?[] { "classification", new VillageFilterDto { ClassificationId = 1 }, 3 };
        yield return new object?[] { "status", new VillageFilterDto { Status = 1 }, 1 };
        yield return new object?[] { "published", new VillageFilterDto { IsPublished = true }, 1 };
    }

    [Theory]
    [MemberData(nameof(FilterCases))]
    public async Task Detailed_export_applies_same_filters_as_village_list(
        string _, VillageFilterDto filter, int expected)
    {
        using var db = CreateDb();
        var user = new FakeCurrentUserService { UserId = 1, DataScope = 1, RegionId = null };
        var listHandler = new GetVillageListQueryHandler(db, user);
        var exportService = new VillageExportService(db, user);

        var listResult = await listHandler.Handle(new GetVillageListQuery(filter), CancellationToken.None);
        var bytes = await exportService.ExportDetailedAsync(filter, CancellationToken.None);

        using var workbook = Open(bytes);
        var sheet = workbook.Worksheet("TH-LN-LNTT");
        DetailRowCount(sheet).Should().Be(expected);
        listResult.TotalCount.Should().Be(expected);
    }

    [Fact]
    public async Task Summary_province_totals_match_detail_rows_and_list_count()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: 1, regionId: null);
        var filter = new VillageFilterDto();

        var bytes = await service.ExportSummaryByProvinceAsync(filter, CancellationToken.None);

        using var workbook = Open(bytes);
        var sheet = workbook.Worksheet("tinhthanh");
        var lastRow = sheet.LastRowUsed()!.RowNumber();
        var dataRows = lastRow - 4; // header dòng 3, dòng cuối là TỔNG CỘNG
        dataRows.Should().Be(2); // Tỉnh Một (2 làng) + Tỉnh Hai (1 làng)

        var totalAll = 0;
        for (var r = 4; r <= lastRow - 1; r++)
        {
            sheet.Cell(r, 3).GetValue<int>().Should().Be(
                sheet.Cell(r, 4).GetValue<int>() + sheet.Cell(r, 5).GetValue<int>());
            totalAll += sheet.Cell(r, 3).GetValue<int>();
        }

        sheet.Cell(lastRow, 3).GetValue<int>().Should().Be(totalAll);
        sheet.Cell(lastRow, 4).GetValue<int>().Should().Be(totalAll - sheet.Cell(lastRow, 5).GetValue<int>());
        sheet.Cell(lastRow, 3).GetValue<int>().Should().Be(3);
        sheet.Cell(lastRow, 4).GetValue<int>().Should().Be(1);
        sheet.Cell(lastRow, 5).GetValue<int>().Should().Be(2);

        var detailBytes = await service.ExportDetailedAsync(filter, CancellationToken.None);
        using var detailWorkbook = Open(detailBytes);
        DetailRowCount(detailWorkbook.Worksheet("TH-LN-LNTT")).Should().Be(totalAll);

        var listHandler = new GetVillageListQueryHandler(
            db, new FakeCurrentUserService { UserId = 1, DataScope = 1, RegionId = null });
        var listResult = await listHandler.Handle(new GetVillageListQuery(filter), CancellationToken.None);
        listResult.TotalCount.Should().Be(totalAll);
    }

    [Fact]
    public async Task Traditional_summary_counts_only_traditional_villages_and_total_matches_detail()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: 1, regionId: null);

        var bytes = await service.ExportSummaryTraditionalAsync(new VillageFilterDto(), CancellationToken.None);

        using var workbook = Open(bytes);
        var sheet = workbook.Worksheet("TH-NgheTT");
        var lastRow = sheet.LastRowUsed()!.RowNumber();
        var sum = 0;
        for (var r = 4; r <= lastRow - 1; r++)
            sum += sheet.Cell(r, 3).GetValue<int>();

        sheet.Cell(lastRow, 3).GetValue<int>().Should().Be(sum).And.Be(2);
        db.CraftVillages.Count(v => v.VillageType != null && v.VillageType.IsTraditional).Should().Be(2);
    }

    [Fact]
    public async Task Export_applies_data_scope_for_tw_province_and_commune()
    {
        using var db = CreateDb();
        var filter = new VillageFilterDto();

        var twService = CreateService(db, dataScope: 1, regionId: null);
        var provinceService = CreateService(db, dataScope: 2, regionId: TestData.Province1Id);
        var communeService = CreateService(db, dataScope: 3, regionId: TestData.Commune1Id);

        DetailRowCount(Open(await twService.ExportDetailedAsync(filter, CancellationToken.None)).Worksheet("TH-LN-LNTT"))
            .Should().Be(3);
        DetailRowCount(Open(await provinceService.ExportDetailedAsync(filter, CancellationToken.None)).Worksheet("TH-LN-LNTT"))
            .Should().Be(2);
        DetailRowCount(Open(await communeService.ExportDetailedAsync(filter, CancellationToken.None)).Worksheet("TH-LN-LNTT"))
            .Should().Be(1);

        using var summary = Open(await provinceService.ExportSummaryByProvinceAsync(filter, CancellationToken.None));
        var sheet = summary.Worksheet("tinhthanh");
        var lastRow = sheet.LastRowUsed()!.RowNumber();
        sheet.Cell(lastRow, 3).GetValue<int>().Should().Be(2);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(2, null)]
    [InlineData(3, null)]
    public async Task Export_fails_closed_when_data_scope_or_region_is_missing(int? dataScope, int? regionId)
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope, regionId);

        var act = () => service.ExportDetailedAsync(new VillageFilterDto(), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task Stats_counts_are_consistent_with_status_semantics()
    {
        using var db = CreateDb();
        var user = new FakeCurrentUserService { UserId = 1, DataScope = 1, RegionId = null };
        var handler = new GetVillageStatsQueryHandler(db, user);

        var result = await handler.Handle(new GetVillageStatsQuery(new VillageFilterDto()), CancellationToken.None);

        result.Data!.TotalVillages.Should().Be(3);
        result.Data.ActiveVillages.Should().Be(1);   // Status = 1
        result.Data.PendingVillages.Should().Be(1);  // Status = 0
        result.Data.PublishedVillages.Should().Be(1);
    }
}
