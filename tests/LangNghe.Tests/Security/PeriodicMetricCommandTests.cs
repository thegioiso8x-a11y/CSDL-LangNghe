using FluentAssertions;
using LangNghe.Application.Features.PeriodicMetric.Commands;
using LangNghe.Application.Features.PeriodicMetric.Dtos;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Security;

public class PeriodicMetricCommandTests
{
    private static CreateMetricDto CreateDto(int villageId = TestData.Village1Id, string period = "2024")
        => new(
            villageId, period, 1,
            false, false, null,
            0m, null, 0m,
            10, 1, null,
            null, null, null,
            1_000m, null, 50,
            null, 2, null,
            null, null,
            false, false, false,
            false, false, false, false, false,
            false, null,
            false, false,
            null, null);

    private static UpdateMetricDto UpdateDto(int villageId = TestData.Village1Id, string period = "2024")
        => new(
            villageId, period, 1,
            false, false, null,
            0m, null, 0m,
            10, 1, null,
            null, null, null,
            1_000m, null, 50,
            null, 2, null,
            null, null,
            false, false, false,
            false, false, false, false, false,
            false, null,
            false, false,
            null, null);

    private static VillagePeriodicMetric SeedMetric(
        LangNghe.Infrastructure.Persistence.LangNgheDbContext db,
        long id = 500,
        int villageId = TestData.Village1Id,
        int communeId = TestData.Commune1Id,
        int provinceId = TestData.Province1Id,
        string period = "2024")
    {
        var metric = new VillagePeriodicMetric
        {
            Id = id,
            CraftVillageId = villageId,
            CommuneId = communeId,
            ProvinceId = provinceId,
            ReportPeriod = period,
            PeriodType = 1,
        };
        db.VillagePeriodicMetrics.Add(metric);
        db.SaveChanges();
        return metric;
    }

    [Fact]
    public async Task Create_checks_ownership_and_sets_region_from_village()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var ownership = new SpyVillageOwnershipService();
        var handler = new CreateMetricCommandHandler(db, new FakeDateTimeProvider(), ownership);

        var id = await handler.Handle(new CreateMetricCommand(CreateDto()), CancellationToken.None);

        id.Should().BePositive();
        ownership.VillageAccessCalls.Should().Contain(TestData.Village1Id);
        var metric = db.VillagePeriodicMetrics.Single(m => m.Id == id);
        metric.CommuneId.Should().Be(TestData.Commune1Id);
        metric.ProvinceId.Should().Be(TestData.Province1Id);
    }

    [Fact]
    public async Task Create_missing_village_returns_not_found()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var handler = new CreateMetricCommandHandler(db, new FakeDateTimeProvider(), new SpyVillageOwnershipService());

        var act = () => handler.Handle(new CreateMetricCommand(CreateDto(villageId: 999_999)), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Create_village_without_parent_province_is_rejected()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        db.Regions.Add(new Region { Id = 31, RegionCode = "03111", Name = "Xã mồ côi", LevelType = 2, IsActive = true });
        db.CraftVillages.Add(new CraftVillage { Id = 201, VillageCode = "039901", Name = "Làng mồ côi", RegionId = 31 });
        db.SaveChanges();
        var handler = new CreateMetricCommandHandler(db, new FakeDateTimeProvider(), new SpyVillageOwnershipService());

        var act = () => handler.Handle(new CreateMetricCommand(CreateDto(villageId: 201)), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task Update_checks_current_and_destination_and_syncs_region()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        SeedMetric(db);
        var ownership = new SpyVillageOwnershipService();
        var handler = new UpdateMetricCommandHandler(db, ownership);

        await handler.Handle(
            new UpdateMetricCommand(500, UpdateDto(villageId: TestData.Village3Id)),
            CancellationToken.None);

        ownership.VillageAccessCalls.Should().Equal(TestData.Village1Id, TestData.Village3Id);
        var metric = db.VillagePeriodicMetrics.Single(m => m.Id == 500);
        metric.CraftVillageId.Should().Be(TestData.Village3Id);
        metric.CommuneId.Should().Be(TestData.Commune3Id);
        metric.ProvinceId.Should().Be(TestData.Province2Id);
    }

    [Fact]
    public async Task Update_without_changing_village_checks_ownership_only_once()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        SeedMetric(db);
        var ownership = new SpyVillageOwnershipService();
        var handler = new UpdateMetricCommandHandler(db, ownership);

        await handler.Handle(new UpdateMetricCommand(500, UpdateDto()), CancellationToken.None);

        ownership.VillageAccessCalls.Should().Equal(TestData.Village1Id);
        db.VillagePeriodicMetrics.Single(m => m.Id == 500).CommuneId.Should().Be(TestData.Commune1Id);
    }

    [Fact]
    public async Task Update_is_blocked_when_destination_village_is_denied()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        SeedMetric(db);
        var ownership = new SpyVillageOwnershipService
        {
            DenyVillageAccessWhen = id => id == TestData.Village2Id,
        };
        var handler = new UpdateMetricCommandHandler(db, ownership);

        var act = () => handler.Handle(
            new UpdateMetricCommand(500, UpdateDto(villageId: TestData.Village2Id)),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
        db.VillagePeriodicMetrics.Single(m => m.Id == 500).CraftVillageId.Should().Be(TestData.Village1Id);
    }

    [Fact]
    public async Task Update_missing_destination_village_returns_not_found()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        SeedMetric(db);
        var handler = new UpdateMetricCommandHandler(db, new SpyVillageOwnershipService());

        var act = () => handler.Handle(
            new UpdateMetricCommand(500, UpdateDto(villageId: 999_999)),
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Delete_checks_ownership_and_removes_metric()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        SeedMetric(db);
        var ownership = new SpyVillageOwnershipService();
        var handler = new DeleteMetricCommandHandler(db, ownership);

        var result = await handler.Handle(new DeleteMetricCommand(500), CancellationToken.None);

        result.Should().BeTrue();
        ownership.VillageAccessCalls.Should().Contain(TestData.Village1Id);
        db.VillagePeriodicMetrics.Any(m => m.Id == 500).Should().BeFalse();
    }

    [Fact]
    public async Task CopyPrevious_copies_latest_period_and_checks_ownership()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        SeedMetric(db, id: 501, period: "2023");
        SeedMetric(db, id: 502, period: "2024");
        var ownership = new SpyVillageOwnershipService();
        var handler = new CopyPreviousMetricCommandHandler(db, new FakeDateTimeProvider(), ownership);

        var id = await handler.Handle(
            new CopyPreviousMetricCommand(TestData.Village1Id, "2025", 1),
            CancellationToken.None);

        ownership.VillageAccessCalls.Should().Contain(TestData.Village1Id);
        db.VillagePeriodicMetrics.Single(m => m.Id == id).ReportPeriod.Should().Be("2025");
    }

    [Fact]
    public async Task CopyPrevious_with_existing_target_period_is_rejected()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        SeedMetric(db, id: 501, period: "2024");
        var handler = new CopyPreviousMetricCommandHandler(db, new FakeDateTimeProvider(), new SpyVillageOwnershipService());

        var act = () => handler.Handle(
            new CopyPreviousMetricCommand(TestData.Village1Id, "2024", 1),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }
}
