using FluentAssertions;
using LangNghe.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Tests;

public class SmokeTests
{
    [Fact]
    public void InMemory_model_can_be_created_and_queried()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);

        var villages = db.CraftVillages.AsNoTracking().Include(v => v.Region).ToList();

        villages.Should().HaveCount(3);
        db.Regions.Should().HaveCount(5);
    }
}
