using ClosedXML.Excel;
using FluentAssertions;
using LangNghe.Application.Features.Aggregation.Services;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Security;

/// <summary>
/// ExportService phải fail-closed khi DataScope thiếu/không hợp lệ, và chỉ xuất đúng địa bàn của user.
/// </summary>
public class ExportServiceDataScopeTests
{
    private const string Period = "2024";

    private static LangNghe.Infrastructure.Persistence.LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);
        db.VillageTimeSeries.AddRange(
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
            },
            new VillageTimeSeries
            {
                RegionId = TestData.Province1Id,
                RegionLevel = 1,
                Period = Period,
                PeriodType = 1,
                TotalVillages = 2,
                TotalLabor = 30,
                TotalRevenue = 300m,
                LastUpdated = DateTime.UtcNow,
            },
            new VillageTimeSeries
            {
                RegionId = TestData.Commune1Id,
                RegionLevel = 2,
                ParentRegionId = TestData.Province1Id,
                Period = Period,
                PeriodType = 1,
                TotalVillages = 1,
                TotalLabor = 10,
                TotalRevenue = 100m,
                LastUpdated = DateTime.UtcNow,
            });
        db.SaveChanges();
        return db;
    }

    private static ExportService CreateService(
        LangNghe.Infrastructure.Persistence.LangNgheDbContext db,
        int? dataScope,
        int? regionId)
    {
        var user = new FakeCurrentUserService { UserId = 1, DataScope = dataScope, RegionId = regionId };
        return new ExportService(db, user);
    }

    private static double FirstMetricValue(byte[] bytes)
    {
        using var workbook = new XLWorkbook(new MemoryStream(bytes));
        return workbook.Worksheet("Đầu ra tổng").Cell(6, 4).GetDouble();
    }

    [Fact]
    public async Task Summary_with_null_data_scope_is_rejected()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: null, regionId: TestData.Commune1Id);

        var act = () => service.ExportSummaryAsync(Period, 1, 0, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*Không xác định được phạm vi dữ liệu*");
    }

    [Fact]
    public async Task Summary_with_unknown_data_scope_is_rejected()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: 4, regionId: TestData.Commune1Id);

        var act = () => service.ExportSummaryAsync(Period, 1, 0, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*Phạm vi dữ liệu (DataScope) không hợp lệ*");
    }

    [Fact]
    public async Task Detail_with_null_data_scope_is_rejected()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: null, regionId: null);

        var act = () => service.ExportDetailAsync(Period, 1, 0, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*Không xác định được phạm vi dữ liệu*");
    }

    [Fact]
    public async Task Detail_with_unknown_data_scope_is_rejected()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: 4, regionId: null);

        var act = () => service.ExportDetailAsync(Period, 1, 0, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*Phạm vi dữ liệu (DataScope) không hợp lệ*");
    }

    [Fact]
    public async Task Province_without_region_is_rejected_instead_of_exporting_national_data()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: 2, regionId: null);

        var act = () => service.ExportSummaryAsync(Period, 1, 0, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*chưa được gán địa bàn*");
    }

    [Fact]
    public async Task Commune_without_region_is_rejected()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: 3, regionId: null);

        var act = () => service.ExportDetailAsync(Period, 1, 0, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*chưa được gán địa bàn*");
    }

    [Fact]
    public async Task Province_with_region_id_zero_uses_own_region()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: 2, regionId: TestData.Province1Id);

        var bytes = await service.ExportSummaryAsync(Period, 1, 0, CancellationToken.None);

        FirstMetricValue(bytes).Should().Be(2);
    }

    [Fact]
    public async Task Commune_with_region_id_zero_uses_own_commune()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: 3, regionId: TestData.Commune1Id);

        var bytes = await service.ExportSummaryAsync(Period, 1, 0, CancellationToken.None);

        FirstMetricValue(bytes).Should().Be(1);
    }

    [Fact]
    public async Task Province_requesting_other_region_is_forbidden()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: 2, regionId: TestData.Province1Id);

        var act = () => service.ExportSummaryAsync(Period, 1, TestData.Province2Id, CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Tw_can_export_national_and_any_region()
    {
        using var db = CreateDb();
        var service = CreateService(db, dataScope: 1, regionId: null);

        FirstMetricValue(await service.ExportSummaryAsync(Period, 1, 0, CancellationToken.None)).Should().Be(3);
        FirstMetricValue(await service.ExportSummaryAsync(Period, 1, TestData.Province1Id, CancellationToken.None))
            .Should().Be(2);
    }
}
