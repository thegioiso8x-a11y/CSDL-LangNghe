using FluentAssertions;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Infrastructure.Services;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Security;

public class VillageOwnershipServiceTests
{
    [Fact]
    public async Task DataScope1_can_access_any_village()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 1 };
        var service = new VillageOwnershipService(user, db);

        await service.ValidateVillageAccessAsync(TestData.Village3Id, CancellationToken.None);
    }

    [Fact]
    public async Task DataScope2_can_access_village_in_own_province()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };
        var service = new VillageOwnershipService(user, db);

        await service.ValidateVillageAccessAsync(TestData.Village1Id, CancellationToken.None);
    }

    [Fact]
    public async Task DataScope2_cannot_access_village_in_other_province()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateVillageAccessAsync(TestData.Village3Id, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task DataScope3_can_access_own_commune_village()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune2Id };
        var service = new VillageOwnershipService(user, db);

        await service.ValidateVillageAccessAsync(TestData.Village2Id, CancellationToken.None);
    }

    [Fact]
    public async Task DataScope3_cannot_access_village_in_other_commune()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune2Id };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateVillageAccessAsync(TestData.Village1Id, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task DataScopeNull_is_fail_closed_on_access_check()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = null };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateVillageAccessAsync(TestData.Village3Id, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*Không xác định được phạm vi dữ liệu*");
    }

    [Fact]
    public async Task DataScopeNull_is_fail_closed_on_create_check()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = null };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateCreateAsync(TestData.Commune1Id, "019999", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*Không xác định được phạm vi dữ liệu*");
    }

    [Fact]
    public async Task UnknownDataScope_is_fail_closed_on_access_check()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 4, RegionId = TestData.Commune1Id };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateVillageAccessAsync(TestData.Village1Id, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*Phạm vi dữ liệu (DataScope) không hợp lệ*");
    }

    [Fact]
    public async Task UnknownDataScope_is_fail_closed_on_create_check()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 4, RegionId = TestData.Commune1Id };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateCreateAsync(TestData.Commune1Id, "019999", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*Phạm vi dữ liệu (DataScope) không hợp lệ*");
    }

    [Fact]
    public async Task Missing_village_throws_NotFound_when_scoped()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateVillageAccessAsync(999_999, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Create_DataScope1_allows_any_region()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 1 };
        var service = new VillageOwnershipService(user, db);

        await service.ValidateCreateAsync(TestData.Commune3Id, "029999", CancellationToken.None);
    }

    [Fact]
    public async Task Create_DataScope2_allows_commune_in_own_province_with_matching_code()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };
        var service = new VillageOwnershipService(user, db);

        await service.ValidateCreateAsync(TestData.Commune1Id, "019999", CancellationToken.None);
    }

    [Fact]
    public async Task Create_DataScope2_rejects_commune_in_other_province()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateCreateAsync(TestData.Commune3Id, "019999", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task Create_DataScope2_rejects_code_with_wrong_province_prefix()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateCreateAsync(TestData.Commune1Id, "029999", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task Create_DataScope3_rejects_other_commune()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune2Id };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateCreateAsync(TestData.Commune1Id, "019999", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task Create_rejects_unknown_region()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateCreateAsync(999_999, "019999", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task Create_rejects_non_commune_level_region()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateCreateAsync(TestData.Province1Id, "019999", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task Create_rejects_invalid_village_code()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateCreateAsync(TestData.Commune1Id, "0", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }
    [Fact]
    public async Task DataScope2_without_region_is_fail_closed()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = null };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateVillageAccessAsync(TestData.Village1Id, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task DataScope2_with_orphan_commune_is_fail_closed()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        db.Regions.Add(new Region { Id = 79, RegionCode = "07777", Name = "Xã mồ côi", LevelType = 2, ParentId = null, IsActive = true });
        db.CraftVillages.Add(new CraftVillage { Id = 320, VillageCode = "077777", Name = "Làng mồ côi", RegionId = 79 });
        db.SaveChanges();
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = null };
        var service = new VillageOwnershipService(user, db);

        var act = () => service.ValidateVillageAccessAsync(320, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }
}
