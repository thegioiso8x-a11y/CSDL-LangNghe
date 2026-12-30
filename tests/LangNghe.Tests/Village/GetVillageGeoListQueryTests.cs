using FluentAssertions;
using LangNghe.Application.Features.Village.Dtos;
using LangNghe.Application.Features.Village.Queries;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Infrastructure.Persistence;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Village;

public class GetVillageGeoListQueryTests
{
    private const int ProvinceVillageId = 104;
    private const int NoCoordinateVillageId = 105;

    private static LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);
        TestData.SeedCatalogs(db);

        var village1 = db.CraftVillages.Single(v => v.Id == TestData.Village1Id);
        var village2 = db.CraftVillages.Single(v => v.Id == TestData.Village2Id);
        var village3 = db.CraftVillages.Single(v => v.Id == TestData.Village3Id);

        village1.Latitude = 21.0000000m;
        village1.Longitude = 105.7000000m;
        village1.IdentifierCode = "01-01111-4-001";
        village1.VillageTypeId = 1;
        village1.IndustryGroupId = 1;
        village1.ClassificationId = 1;
        village1.Status = 1;
        village1.IsPublished = true;

        village2.Latitude = 21.1000000m;
        village2.Longitude = 105.8000000m;
        village2.VillageTypeId = null;
        village2.IndustryGroupId = 1;
        village2.ClassificationId = null;
        village2.Status = 1;
        village2.IsPublished = true;

        village3.Latitude = 21.2000000m;
        village3.Longitude = 105.9000000m;
        village3.VillageTypeId = 1;
        village3.IndustryGroupId = 1;
        village3.ClassificationId = 1;
        village3.Status = 1;
        village3.IsPublished = true;

        db.CraftVillages.AddRange(
            new CraftVillage
            {
                Id = ProvinceVillageId,
                VillageCode = "019903",
                Name = "Làng Bốn",
                RegionId = TestData.Province1Id,
                Latitude = 21.0500000m,
                Longitude = 105.7500000m,
                VillageTypeId = 1,
                IndustryGroupId = null,
                ClassificationId = 1,
                Status = 2,
                IsPublished = false,
                RowVersion = new byte[] { 1 },
            },
            new CraftVillage
            {
                Id = NoCoordinateVillageId,
                VillageCode = "019904",
                Name = "Làng Năm",
                RegionId = TestData.Commune1Id,
                Latitude = null,
                Longitude = null,
                VillageTypeId = 1,
                IndustryGroupId = 1,
                ClassificationId = 1,
                Status = 1,
                IsPublished = true,
                RowVersion = new byte[] { 1 },
            });
        db.SaveChanges();

        return db;
    }

    private static GetVillageGeoListQueryHandler CreateHandler(
        LangNgheDbContext db,
        FakeCurrentUserService user)
        => new(db, user);

    private static FakeCurrentUserService AllScopeUser()
        => new() { UserId = 1, DataScope = 1, RegionId = null };

    [Fact]
    public async Task Empty_filter_returns_total_including_villages_without_coordinates()
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, AllScopeUser());

        var response = await handler.Handle(new GetVillageGeoListQuery(new VillageFilterDto()), CancellationToken.None);

        response.Data.Should().NotBeNull();
        response.Data!.TotalCount.Should().Be(5);
        response.Data.Items.Should().HaveCount(4);
        response.Data.Items.Should().NotContain(i => i.Id == NoCoordinateVillageId);
        response.Data.Items.Select(i => i.Name).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task Geo_items_expose_region_ids_for_map_popup_and_filtering()
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, AllScopeUser());

        var response = await handler.Handle(new GetVillageGeoListQuery(new VillageFilterDto()), CancellationToken.None);

        var village1 = response.Data!.Items.Single(i => i.Id == TestData.Village1Id);
        village1.ProvinceId.Should().Be(TestData.Province1Id);
        village1.CommuneId.Should().Be(TestData.Commune1Id);
        village1.ProvinceName.Should().Be("Tỉnh Một");
        village1.CommuneName.Should().Be("Xã Một");
        village1.IdentifierCode.Should().Be("01-01111-4-001");
    }

    public static IEnumerable<object?[]> RegionFilterCases()
    {
        yield return new object?[]
        {
            "province-only",
            new VillageFilterDto { ProvinceId = TestData.Province1Id },
            4,
            3,
        };
        yield return new object?[]
        {
            "commune-only",
            new VillageFilterDto { CommuneId = TestData.Commune1Id },
            2,
            1,
        };
        yield return new object?[]
        {
            "province-and-commune",
            new VillageFilterDto { ProvinceId = TestData.Province1Id, CommuneId = TestData.Commune1Id },
            2,
            1,
        };
        yield return new object?[]
        {
            "mismatched-province-commune",
            new VillageFilterDto { ProvinceId = TestData.Province2Id, CommuneId = TestData.Commune1Id },
            0,
            0,
        };
    }

    [Theory]
    [MemberData(nameof(RegionFilterCases))]
    public async Task Region_filter_handles_all_province_commune_combinations(
        string _, VillageFilterDto filter, int expectedTotal, int expectedItems)
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, AllScopeUser());

        var response = await handler.Handle(new GetVillageGeoListQuery(filter), CancellationToken.None);

        response.Data!.TotalCount.Should().Be(expectedTotal);
        response.Data.Items.Should().HaveCount(expectedItems);
    }

    [Fact]
    public async Task Province_filter_includes_commune_children_and_direct_province_villages()
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, AllScopeUser());

        var response = await handler.Handle(
            new GetVillageGeoListQuery(new VillageFilterDto { ProvinceId = TestData.Province1Id }),
            CancellationToken.None);

        response.Data!.Items.Select(i => i.Id).Should().BeEquivalentTo(new[]
        {
            TestData.Village1Id,
            TestData.Village2Id,
            ProvinceVillageId,
        });
    }

    public static IEnumerable<object?[]> CombinedFilterCases()
    {
        yield return new object?[]
        {
            "village-type",
            new VillageFilterDto { ProvinceId = TestData.Province1Id, VillageTypeId = 1 },
            3,
            2,
        };
        yield return new object?[]
        {
            "industry-group",
            new VillageFilterDto { ProvinceId = TestData.Province1Id, IndustryGroupId = 1 },
            3,
            2,
        };
        yield return new object?[]
        {
            "classification",
            new VillageFilterDto { ProvinceId = TestData.Province1Id, ClassificationId = 1 },
            3,
            2,
        };
        yield return new object?[]
        {
            "status",
            new VillageFilterDto { ProvinceId = TestData.Province1Id, Status = 1 },
            3,
            2,
        };
        yield return new object?[]
        {
            "is-published",
            new VillageFilterDto { ProvinceId = TestData.Province1Id, IsPublished = false },
            1,
            1,
        };
    }

    [Theory]
    [MemberData(nameof(CombinedFilterCases))]
    public async Task Filters_combine_with_and_semantics(
        string _, VillageFilterDto filter, int expectedTotal, int expectedItems)
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, AllScopeUser());

        var response = await handler.Handle(new GetVillageGeoListQuery(filter), CancellationToken.None);

        response.Data!.TotalCount.Should().Be(expectedTotal);
        response.Data.Items.Should().HaveCount(expectedItems);
    }

    [Fact]
    public async Task All_filters_combine_and_keyword_is_trimmed()
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, AllScopeUser());

        var response = await handler.Handle(
            new GetVillageGeoListQuery(new VillageFilterDto
            {
                ProvinceId = TestData.Province1Id,
                VillageTypeId = 1,
                IndustryGroupId = 1,
                ClassificationId = 1,
                Status = 1,
                IsPublished = true,
                Keyword = "  Làng  ",
            }),
            CancellationToken.None);

        response.Data!.TotalCount.Should().Be(2);
        response.Data.Items.Should().ContainSingle(i => i.Id == TestData.Village1Id);
    }

    [Fact]
    public async Task Keyword_matches_trimmed_village_name_and_code()
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, AllScopeUser());

        var byName = await handler.Handle(
            new GetVillageGeoListQuery(new VillageFilterDto { Keyword = "  Làng Một  " }),
            CancellationToken.None);
        var byCode = await handler.Handle(
            new GetVillageGeoListQuery(new VillageFilterDto { Keyword = "019903" }),
            CancellationToken.None);
        var byIdentifier = await handler.Handle(
            new GetVillageGeoListQuery(new VillageFilterDto { Keyword = "01111-4-001" }),
            CancellationToken.None);

        byName.Data!.TotalCount.Should().Be(1);
        byName.Data.Items.Should().ContainSingle(i => i.Id == TestData.Village1Id);
        byCode.Data!.TotalCount.Should().Be(1);
        byCode.Data.Items.Should().ContainSingle(i => i.Id == ProvinceVillageId);
        byIdentifier.Data!.TotalCount.Should().Be(1);
        byIdentifier.Data.Items.Should().ContainSingle(i => i.Id == TestData.Village1Id);
    }

    [Fact]
    public async Task DataScope1_sees_all_filtered_villages()
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, new FakeCurrentUserService { UserId = 1, DataScope = 1 });

        var response = await handler.Handle(new GetVillageGeoListQuery(new VillageFilterDto()), CancellationToken.None);

        response.Data!.TotalCount.Should().Be(5);
        response.Data.Items.Should().HaveCount(4);
    }

    [Fact]
    public async Task DataScope2_counts_and_returns_only_own_province()
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, new FakeCurrentUserService
        {
            UserId = 1,
            DataScope = 2,
            RegionId = TestData.Province1Id,
        });

        var response = await handler.Handle(new GetVillageGeoListQuery(new VillageFilterDto()), CancellationToken.None);

        response.Data!.TotalCount.Should().Be(4);
        response.Data.Items.Should().HaveCount(3);
        response.Data.Items.Should().OnlyContain(i =>
            i.ProvinceId == TestData.Province1Id || i.CommuneId == TestData.Province1Id);
    }

    [Fact]
    public async Task DataScope3_counts_and_returns_only_own_commune()
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, new FakeCurrentUserService
        {
            UserId = 1,
            DataScope = 3,
            RegionId = TestData.Commune1Id,
        });

        var response = await handler.Handle(new GetVillageGeoListQuery(new VillageFilterDto()), CancellationToken.None);

        response.Data!.TotalCount.Should().Be(2);
        response.Data.Items.Should().ContainSingle(i => i.Id == TestData.Village1Id);
    }

    [Fact]
    public async Task DataScope_outside_filter_cannot_read_other_province()
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, new FakeCurrentUserService
        {
            UserId = 1,
            DataScope = 2,
            RegionId = TestData.Province1Id,
        });

        var response = await handler.Handle(
            new GetVillageGeoListQuery(new VillageFilterDto { ProvinceId = TestData.Province2Id }),
            CancellationToken.None);

        response.Data!.TotalCount.Should().Be(0);
        response.Data.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Missing_data_scope_fails_closed()
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, new FakeCurrentUserService { UserId = 1, DataScope = null });

        var act = () => handler.Handle(new GetVillageGeoListQuery(new VillageFilterDto()), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*Không xác định được phạm vi dữ liệu*");
    }

    [Fact]
    public async Task Unknown_data_scope_fails_closed()
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, new FakeCurrentUserService { UserId = 1, DataScope = 4, RegionId = 999 });

        var act = () => handler.Handle(new GetVillageGeoListQuery(new VillageFilterDto()), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*DataScope*");
    }

    [Fact]
    public async Task Scoped_user_without_region_fails_closed()
    {
        using var db = CreateDb();
        var handler = CreateHandler(db, new FakeCurrentUserService { UserId = 1, DataScope = 2, RegionId = null });

        var act = () => handler.Handle(new GetVillageGeoListQuery(new VillageFilterDto()), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*RegionId*");
    }
}
