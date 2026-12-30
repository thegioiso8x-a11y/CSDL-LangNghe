using FluentAssertions;
using LangNghe.Application.Features.Village.Commands;
using LangNghe.Application.Features.Village.Dtos;
using LangNghe.Application.Features.Village.Services;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Security;

public class VillageCommandTests
{
    private const string RowVersion1 = "AQ=="; // base64 của byte[] { 1 }

    private static UpdateVillageDto BuildDto(
        string villageCode = "019901",
        string name = "Làng Một (sửa)",
        int regionId = TestData.Commune1Id,
        string rowVersion = RowVersion1)
        => new(
            villageCode,
            name,
            regionId,
            "Địa chỉ mới",
            null,
            null,
            null,
            "QĐ-01/2020",
            new DateTime(2020, 1, 15),
            1,
            1,
            1,
            false,
            0,
            rowVersion);

    [Fact]
    public async Task Update_with_correct_rowversion_succeeds_and_checks_ownership()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var ownership = new SpyVillageOwnershipService();
        var handler = new UpdateVillageCommandHandler(db, new FakeCurrentUserService(), ownership, new VillageIdentifierGenerator(db));

        var result = await handler.Handle(new UpdateVillageCommand(TestData.Village1Id, BuildDto()), CancellationToken.None);

        result.Should().BeTrue();
        db.CraftVillages.Single(v => v.Id == TestData.Village1Id).Name.Should().Be("Làng Một (sửa)");
        ownership.VillageAccessCalls.Should().Contain(TestData.Village1Id);
    }

    [Fact]
    public async Task Update_with_stale_rowversion_is_rejected_without_changes()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var ownership = new SpyVillageOwnershipService();
        var handler = new UpdateVillageCommandHandler(db, new FakeCurrentUserService(), ownership, new VillageIdentifierGenerator(db));

        var act = () => handler.Handle(
            new UpdateVillageCommand(TestData.Village1Id, BuildDto(rowVersion: "Ag==")),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*đã bị thay đổi*");
        db.CraftVillages.Single(v => v.Id == TestData.Village1Id).Name.Should().Be("Làng Một");
    }

    [Fact]
    public async Task Update_changing_region_checks_destination_and_syncs_region()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var ownership = new SpyVillageOwnershipService();
        var handler = new UpdateVillageCommandHandler(db, new FakeCurrentUserService(), ownership, new VillageIdentifierGenerator(db));

        await handler.Handle(
            new UpdateVillageCommand(TestData.Village1Id, BuildDto(regionId: TestData.Commune2Id)),
            CancellationToken.None);

        ownership.CreateCalls.Should().Contain((TestData.Commune2Id, "019901"));
        db.CraftVillages.Single(v => v.Id == TestData.Village1Id).RegionId.Should().Be(TestData.Commune2Id);
    }

    [Fact]
    public async Task Update_changing_village_code_checks_destination_code()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var ownership = new SpyVillageOwnershipService();
        var handler = new UpdateVillageCommandHandler(db, new FakeCurrentUserService(), ownership, new VillageIdentifierGenerator(db));

        await handler.Handle(
            new UpdateVillageCommand(TestData.Village1Id, BuildDto(villageCode: "019999")),
            CancellationToken.None);

        ownership.CreateCalls.Should().Contain((TestData.Commune1Id, "019999"));
    }

    [Fact]
    public async Task Update_is_blocked_when_destination_region_is_denied()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var ownership = new SpyVillageOwnershipService { DenyCreate = true };
        var handler = new UpdateVillageCommandHandler(db, new FakeCurrentUserService(), ownership, new VillageIdentifierGenerator(db));

        var act = () => handler.Handle(
            new UpdateVillageCommand(TestData.Village1Id, BuildDto(regionId: TestData.Commune2Id)),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
        db.CraftVillages.Single(v => v.Id == TestData.Village1Id).RegionId.Should().Be(TestData.Commune1Id);
    }

    [Fact]
    public async Task Update_with_duplicated_village_code_is_rejected()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var handler = new UpdateVillageCommandHandler(db, new FakeCurrentUserService(), new SpyVillageOwnershipService(), new VillageIdentifierGenerator(db));

        var act = () => handler.Handle(
            new UpdateVillageCommand(TestData.Village1Id, BuildDto(villageCode: "019902")),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*đã tồn tại*");
    }

    [Fact]
    public async Task Delete_succeeds_when_no_related_data()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var ownership = new SpyVillageOwnershipService();
        var handler = new DeleteVillageCommandHandler(db, ownership);

        var result = await handler.Handle(new DeleteVillageCommand(TestData.Village2Id), CancellationToken.None);

        result.Should().BeTrue();
        db.CraftVillages.Any(v => v.Id == TestData.Village2Id).Should().BeFalse();
        ownership.VillageAccessCalls.Should().Contain(TestData.Village2Id);
    }

    [Fact]
    public async Task Delete_is_blocked_when_related_data_exists()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        db.Products.Add(new Product { Id = 1, CraftVillageId = TestData.Village1Id, Name = "SP 1" });
        db.SaveChanges();
        var handler = new DeleteVillageCommandHandler(db, new SpyVillageOwnershipService());

        var act = () => handler.Handle(new DeleteVillageCommand(TestData.Village1Id), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
        db.CraftVillages.Any(v => v.Id == TestData.Village1Id).Should().BeTrue();
    }

    [Fact]
    public async Task Delete_is_blocked_when_ownership_denied()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var ownership = new SpyVillageOwnershipService { DenyVillageAccessWhen = id => id == TestData.Village2Id };
        var handler = new DeleteVillageCommandHandler(db, ownership);

        var act = () => handler.Handle(new DeleteVillageCommand(TestData.Village2Id), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
        db.CraftVillages.Any(v => v.Id == TestData.Village2Id).Should().BeTrue();
    }

    [Fact]
    public async Task Delete_missing_village_returns_not_found()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var handler = new DeleteVillageCommandHandler(db, new SpyVillageOwnershipService());

        var act = () => handler.Handle(new DeleteVillageCommand(999_999), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
    [Fact]
    public async Task Update_with_empty_rowversion_is_rejected()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var handler = new UpdateVillageCommandHandler(
            db, new FakeCurrentUserService(), new SpyVillageOwnershipService(), new VillageIdentifierGenerator(db));

        var act = () => handler.Handle(
            new UpdateVillageCommand(TestData.Village1Id, BuildDto(rowVersion: string.Empty)),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*đã bị thay đổi*");
        db.CraftVillages.Single(v => v.Id == TestData.Village1Id).Name.Should().Be("Làng Một");
    }

    [Fact]
    public async Task Update_village_outside_scope_is_blocked_by_real_ownership_check()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune2Id };
        var handler = new UpdateVillageCommandHandler(
            db, user, new LangNghe.Infrastructure.Services.VillageOwnershipService(user, db), new VillageIdentifierGenerator(db));

        var act = () => handler.Handle(
            new UpdateVillageCommand(TestData.Village1Id, BuildDto()),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*không có quyền*");
        db.CraftVillages.Single(v => v.Id == TestData.Village1Id).Name.Should().Be("Làng Một");
    }

    [Fact]
    public async Task Delete_is_blocked_when_metric_exists()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        db.VillagePeriodicMetrics.Add(new VillagePeriodicMetric
        {
            Id = 1,
            CraftVillageId = TestData.Village2Id,
            CommuneId = TestData.Commune2Id,
            ProvinceId = TestData.Province1Id,
            ReportPeriod = "2024",
            PeriodType = 1,
        });
        db.SaveChanges();
        var handler = new DeleteVillageCommandHandler(db, new SpyVillageOwnershipService());

        var act = () => handler.Handle(new DeleteVillageCommand(TestData.Village2Id), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*dữ liệu liên quan*");
        db.CraftVillages.Any(v => v.Id == TestData.Village2Id).Should().BeTrue();
    }
}
