using FluentAssertions;
using LangNghe.Application.Features.PeriodicMetric.Commands;
using LangNghe.Application.Features.PeriodicMetric.Queries;
using LangNghe.Application.Features.Village.Queries;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Infrastructure.Services;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Security;

/// <summary>
/// Chống IDOR ở tầng truy vấn/command: dữ liệu ngoài phạm vi phải không đọc/sửa/xóa được
/// dù client biết chính xác Id.
/// </summary>
public class DataScopeIdorTests
{
    private static LangNghe.Infrastructure.Persistence.LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);
        return db;
    }

    private static void SeedMetrics(LangNghe.Infrastructure.Persistence.LangNgheDbContext db)
    {
        db.VillagePeriodicMetrics.AddRange(
            new VillagePeriodicMetric
            {
                Id = 1,
                CraftVillageId = TestData.Village1Id,
                CommuneId = TestData.Commune1Id,
                ProvinceId = TestData.Province1Id,
                ReportPeriod = "2024",
                PeriodType = 1,
            },
            new VillagePeriodicMetric
            {
                Id = 2,
                CraftVillageId = TestData.Village3Id,
                CommuneId = TestData.Commune3Id,
                ProvinceId = TestData.Province2Id,
                ReportPeriod = "2024",
                PeriodType = 1,
            });
        db.SaveChanges();
    }

    [Fact]
    public async Task Get_village_by_id_is_allowed_inside_scope()
    {
        using var db = CreateDb();
        var handler = new GetVillageByIdQueryHandler(db, new FakeCurrentUserService
        {
            DataScope = 3,
            RegionId = TestData.Commune1Id,
        });

        var village = await handler.Handle(new GetVillageByIdQuery(TestData.Village1Id), CancellationToken.None);

        village.Id.Should().Be(TestData.Village1Id);
    }

    [Fact]
    public async Task Get_village_by_id_outside_scope_returns_not_found_instead_of_data()
    {
        using var db = CreateDb();
        var handler = new GetVillageByIdQueryHandler(db, new FakeCurrentUserService
        {
            DataScope = 2,
            RegionId = TestData.Province1Id,
        });

        var act = () => handler.Handle(new GetVillageByIdQuery(TestData.Village3Id), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Get_metric_by_id_is_allowed_inside_scope()
    {
        using var db = CreateDb();
        SeedMetrics(db);
        var handler = new GetMetricByIdQueryHandler(db, new FakeCurrentUserService
        {
            DataScope = 3,
            RegionId = TestData.Commune3Id,
        });

        var metric = await handler.Handle(new GetMetricByIdQuery(2), CancellationToken.None);

        metric.Id.Should().Be(2);
    }

    [Fact]
    public async Task Get_metric_by_id_outside_scope_returns_not_found_instead_of_data()
    {
        using var db = CreateDb();
        SeedMetrics(db);
        var handler = new GetMetricByIdQueryHandler(db, new FakeCurrentUserService
        {
            DataScope = 2,
            RegionId = TestData.Province2Id,
        });

        var act = () => handler.Handle(new GetMetricByIdQuery(1), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Delete_metric_outside_scope_is_blocked_and_data_is_kept()
    {
        using var db = CreateDb();
        SeedMetrics(db);
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune2Id };
        var handler = new DeleteMetricCommandHandler(db, new VillageOwnershipService(user, db));

        var act = () => handler.Handle(new DeleteMetricCommand(1), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
        db.VillagePeriodicMetrics.Any(m => m.Id == 1).Should().BeTrue();
    }

    [Fact]
    public async Task Delete_metric_inside_scope_is_allowed()
    {
        using var db = CreateDb();
        SeedMetrics(db);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };
        var handler = new DeleteMetricCommandHandler(db, new VillageOwnershipService(user, db));

        var result = await handler.Handle(new DeleteMetricCommand(1), CancellationToken.None);

        result.Should().BeTrue();
        db.VillagePeriodicMetrics.Any(m => m.Id == 1).Should().BeFalse();
    }

    [Fact]
    public async Task Unknown_data_scope_is_rejected_by_village_ownership()
    {
        using var db = CreateDb();
        var user = new FakeCurrentUserService { DataScope = 4, RegionId = TestData.Commune2Id };
        var handler = new LangNghe.Infrastructure.Services.VillageOwnershipService(user, db);

        var act = () => handler.ValidateVillageAccessAsync(TestData.Village1Id, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*Phạm vi dữ liệu (DataScope) không hợp lệ*");
    }

    [Fact]
    public async Task Null_data_scope_is_rejected_by_village_ownership()
    {
        using var db = CreateDb();
        var user = new FakeCurrentUserService { DataScope = null };
        var handler = new LangNghe.Infrastructure.Services.VillageOwnershipService(user, db);

        var act = () => handler.ValidateVillageAccessAsync(TestData.Village1Id, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*Không xác định được phạm vi dữ liệu*");
    }
}
