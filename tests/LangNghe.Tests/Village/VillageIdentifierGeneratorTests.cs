using FluentAssertions;
using LangNghe.Application.Features.Village.Commands;
using LangNghe.Application.Features.Village.Dtos;
using LangNghe.Application.Features.Village.Services;
using LangNghe.Domain.Entities;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Village;

public class VillageIdentifierGeneratorTests
{
    private const string RowVersion1 = "AQ==";

    [Fact]
    public async Task Generate_increments_stt_per_commune_and_industry_group()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        db.CraftVillages.Add(new CraftVillage
        {
            Id = 501,
            VillageCode = "019801",
            Name = "Làng A",
            RegionId = TestData.Commune1Id,
            IndustryGroupId = 4,
            IdentifierCode = "01-01111-4-001",
            RowVersion = new byte[] { 1 }
        });
        db.SaveChanges();
        var service = new VillageIdentifierGenerator(db);

        var next = await service.GenerateAsync(TestData.Commune1Id, 4, null, CancellationToken.None);
        var otherGroup = await service.GenerateAsync(TestData.Commune1Id, 5, null, CancellationToken.None);
        var otherCommune = await service.GenerateAsync(TestData.Commune2Id, 4, null, CancellationToken.None);

        next.Should().Be("01-01111-4-002");
        otherGroup.Should().Be("01-01111-5-001");
        otherCommune.Should().Be("01-01222-4-001");
    }

    [Fact]
    public async Task Generate_returns_null_when_data_missing_or_invalid()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        db.Regions.Add(new Region { Id = 90, RegionCode = "ABC", Name = "Xã lỗi", LevelType = 2, ParentId = TestData.Province1Id, IsActive = true });
        db.Regions.Add(new Region { Id = 91, RegionCode = "01999", Name = "Xã mồ côi", LevelType = 2, ParentId = null, IsActive = true });
        db.Regions.Add(new Region { Id = 92, RegionCode = "01998", Name = "Xã cha lỗi", LevelType = 2, ParentId = 90, IsActive = true });
        db.SaveChanges();
        var service = new VillageIdentifierGenerator(db);

        (await service.GenerateAsync(TestData.Commune1Id, null, null, CancellationToken.None)).Should().BeNull();
        (await service.GenerateAsync(null, 4, null, CancellationToken.None)).Should().BeNull();
        (await service.GenerateAsync(90, 4, null, CancellationToken.None)).Should().BeNull();
        (await service.GenerateAsync(91, 4, null, CancellationToken.None)).Should().BeNull();
        (await service.GenerateAsync(92, 4, null, CancellationToken.None)).Should().BeNull();
        (await service.GenerateAsync(9999, 4, null, CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task Generate_keeps_four_digits_when_stt_exceeds_999()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        db.CraftVillages.Add(new CraftVillage
        {
            Id = 502,
            VillageCode = "019802",
            Name = "Làng 999",
            RegionId = TestData.Commune1Id,
            IndustryGroupId = 4,
            IdentifierCode = "01-01111-4-999",
            RowVersion = new byte[] { 1 }
        });
        db.SaveChanges();
        var service = new VillageIdentifierGenerator(db);

        var next = await service.GenerateAsync(TestData.Commune1Id, 4, null, CancellationToken.None);

        next.Should().Be("01-01111-4-1000");
        next!.Length.Should().BeLessThanOrEqualTo(30);
    }

    [Fact]
    public async Task Create_command_sets_identifier_code()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var handler = new CreateVillageCommandHandler(
            db,
            new SpyVillageOwnershipService(),
            new FakeCurrentUserService(),
            new VillageIdentifierGenerator(db));

        var id = await handler.Handle(new CreateVillageCommand(new CreateVillageDto(
            "019803", "Làng Tạo Mới", TestData.Commune1Id, null, null, null, null, null, null, null, null, 4, false)),
            CancellationToken.None);

        db.CraftVillages.Single(v => v.Id == id).IdentifierCode.Should().Be("01-01111-4-001");
    }

    [Fact]
    public async Task Update_keeps_identifier_when_combo_unchanged_and_regenerates_when_changed()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var village = db.CraftVillages.Single(v => v.Id == TestData.Village1Id);
        village.IndustryGroupId = 4;
        village.IdentifierCode = "01-01111-4-001";
        db.SaveChanges();

        var handler = new UpdateVillageCommandHandler(
            db,
            new FakeCurrentUserService(),
            new SpyVillageOwnershipService(),
            new VillageIdentifierGenerator(db));

        var sameComboDto = new UpdateVillageDto(
            "019901", "Làng Một (sửa)", TestData.Commune1Id, null, null, null, null, null, null, null, null, 4, false, 0, RowVersion1);
        await handler.Handle(new UpdateVillageCommand(TestData.Village1Id, sameComboDto), CancellationToken.None);
        db.CraftVillages.Single(v => v.Id == TestData.Village1Id).IdentifierCode.Should().Be("01-01111-4-001");

        var currentRowVersion = Convert.ToBase64String(db.CraftVillages.Single(v => v.Id == TestData.Village1Id).RowVersion);
        var changedComboDto = sameComboDto with { RegionId = TestData.Commune2Id, RowVersionBase64 = currentRowVersion };
        await handler.Handle(new UpdateVillageCommand(TestData.Village1Id, changedComboDto), CancellationToken.None);
        db.CraftVillages.Single(v => v.Id == TestData.Village1Id).IdentifierCode.Should().Be("01-01222-4-001");
    }
}
