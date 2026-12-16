using FluentAssertions;
using LangNghe.Application.Common;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Security;

public class DataScopeFilterTests
{
    private static LangNghe.Infrastructure.Persistence.LangNgheDbContext CreateSeededContext()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);

        db.Products.AddRange(
            new Product { Id = 1, CraftVillageId = TestData.Village1Id, Name = "SP 1" },
            new Product { Id = 2, CraftVillageId = TestData.Village3Id, Name = "SP 2" });
        db.Artisans.AddRange(
            new Artisan { Id = 1, CraftVillageId = TestData.Village1Id, FullName = "NN 1" },
            new Artisan { Id = 2, CraftVillageId = TestData.Village3Id, FullName = "NN 2" });
        db.VillagePeriodicMetrics.AddRange(
            new VillagePeriodicMetric { Id = 1, CraftVillageId = TestData.Village1Id, CommuneId = TestData.Commune1Id, ProvinceId = TestData.Province1Id, ReportPeriod = "2024", PeriodType = 1 },
            new VillagePeriodicMetric { Id = 2, CraftVillageId = TestData.Village3Id, CommuneId = TestData.Commune3Id, ProvinceId = TestData.Province2Id, ReportPeriod = "2024", PeriodType = 1 });
        db.SaveChanges();

        return db;
    }

    [Fact]
    public void DataScope1_sees_all_villages()
    {
        using var db = CreateSeededContext();
        var user = new FakeCurrentUserService { DataScope = 1 };

        var result = db.CraftVillages.ApplyDataScopeFilter(user).Select(v => v.Id).ToList();

        result.Should().BeEquivalentTo(new[] { TestData.Village1Id, TestData.Village2Id, TestData.Village3Id });
    }

    [Fact]
    public void DataScope2_sees_only_villages_in_own_province()
    {
        using var db = CreateSeededContext();
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };

        var result = db.CraftVillages.ApplyDataScopeFilter(user).Select(v => v.Id).ToList();

        result.Should().BeEquivalentTo(new[] { TestData.Village1Id, TestData.Village2Id });
    }

    [Fact]
    public void DataScope3_sees_only_own_commune()
    {
        using var db = CreateSeededContext();
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune2Id };

        var result = db.CraftVillages.ApplyDataScopeFilter(user).Select(v => v.Id).ToList();

        result.Should().BeEquivalentTo(new[] { TestData.Village2Id });
    }

    [Fact]
    public void DataScopeNull_is_fail_closed_for_every_filtered_entity()
    {
        using var db = CreateSeededContext();
        var user = new FakeCurrentUserService { DataScope = null };

        var acts = new Func<object>[]
        {
            () => db.CraftVillages.ApplyDataScopeFilter(user).ToList(),
            () => db.Products.ApplyDataScopeFilter(user).ToList(),
            () => db.Artisans.ApplyDataScopeFilter(user).ToList(),
            () => db.VillagePeriodicMetrics.ApplyDataScopeFilter(user).ToList(),
            () => db.SubmissionWorkflows.ApplyDataScopeFilter(user).ToList(),
        };

        foreach (var act in acts)
        {
            act.Should().Throw<BusinessException>()
                .WithMessage("*Không xác định được phạm vi dữ liệu*");
        }
    }

    [Fact]
    public void UnknownDataScope_is_fail_closed_for_every_filtered_entity()
    {
        using var db = CreateSeededContext();
        var user = new FakeCurrentUserService { DataScope = 4, RegionId = 999 };

        var acts = new Func<object>[]
        {
            () => db.CraftVillages.ApplyDataScopeFilter(user).ToList(),
            () => db.Products.ApplyDataScopeFilter(user).ToList(),
            () => db.Artisans.ApplyDataScopeFilter(user).ToList(),
            () => db.VillagePeriodicMetrics.ApplyDataScopeFilter(user).ToList(),
            () => db.SubmissionWorkflows.ApplyDataScopeFilter(user).ToList(),
        };

        foreach (var act in acts)
        {
            act.Should().Throw<BusinessException>()
                .WithMessage("*Phạm vi dữ liệu (DataScope) không hợp lệ*");
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void Scoped_user_without_region_is_fail_closed_for_villages(int dataScope)
    {
        using var db = CreateSeededContext();
        var user = new FakeCurrentUserService { DataScope = dataScope, RegionId = null };

        var act = () => db.CraftVillages.ApplyDataScopeFilter(user).ToList();

        act.Should().Throw<BusinessException>().WithMessage("*chưa được gán địa bàn*");
    }

    [Fact]
    public void Product_filter_follows_village_scope()
    {
        using var db = CreateSeededContext();
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune1Id };

        var result = db.Products.ApplyDataScopeFilter(user).Select(p => p.Id).ToList();

        result.Should().BeEquivalentTo(new[] { 1 });
    }

    [Fact]
    public void Artisan_filter_follows_village_scope()
    {
        using var db = CreateSeededContext();
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province2Id };

        var result = db.Artisans.ApplyDataScopeFilter(user).Select(a => a.Id).ToList();

        result.Should().BeEquivalentTo(new[] { 2 });
    }

    [Fact]
    public void Metric_filter_uses_province_and_commune_columns()
    {
        using var db = CreateSeededContext();

        var provinceUser = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };
        db.VillagePeriodicMetrics.ApplyDataScopeFilter(provinceUser).Select(m => m.Id).ToList()
            .Should().BeEquivalentTo(new long[] { 1 });

        var communeUser = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune3Id };
        db.VillagePeriodicMetrics.ApplyDataScopeFilter(communeUser).Select(m => m.Id).ToList()
            .Should().BeEquivalentTo(new long[] { 2 });
    }

    [Fact]
    public void Submission_filter_follows_village_scope_for_province_and_commune()
    {
        using var db = CreateSeededContext();
        db.SubmissionWorkflows.AddRange(
            new SubmissionWorkflow { Id = 1, CraftVillageId = TestData.Village1Id, ReportPeriod = "2024", CurrentStatus = 1, CreatedByXa = 1 },
            new SubmissionWorkflow { Id = 2, CraftVillageId = TestData.Village3Id, ReportPeriod = "2024", CurrentStatus = 1, CreatedByXa = 1 });
        db.SaveChanges();

        var provinceUser = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };
        db.SubmissionWorkflows.ApplyDataScopeFilter(provinceUser).Select(x => x.Id).ToList()
            .Should().BeEquivalentTo(new long[] { 1 });

        var communeUser = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune3Id };
        db.SubmissionWorkflows.ApplyDataScopeFilter(communeUser).Select(x => x.Id).ToList()
            .Should().BeEquivalentTo(new long[] { 2 });
    }
}
