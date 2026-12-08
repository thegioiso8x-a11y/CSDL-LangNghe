using ClosedXML.Excel;
using FluentAssertions;
using LangNghe.Application.Features.Import.Constants;
using LangNghe.Application.Features.Import.Services;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Import;

/// <summary>
/// Template MONTHLY sinh dữ liệu mẫu theo đúng phạm vi địa bàn của tài khoản (chống lộ dữ liệu chéo tỉnh/xã).
/// </summary>
public class MonthlyTemplateTests
{
    private static LangNghe.Infrastructure.Persistence.LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);
        TestData.SeedCatalogs(db);
        TestData.SeedMonthlyImportConfigs(db);
        return db;
    }

    private static async Task<XLWorkbook> GenerateAsync(
        LangNghe.Infrastructure.Persistence.LangNgheDbContext db,
        FakeCurrentUserService user)
    {
        var service = new ExcelTemplateService(db, user);
        var bytes = await service.GenerateTemplateAsync(ImportTemplateCode.MONTHLY, CancellationToken.None);
        return new XLWorkbook(new MemoryStream(bytes));
    }

    private static List<string> VillageCodesInWorkbook(XLWorkbook workbook)
    {
        var sheet = workbook.Worksheet("Dữ liệu");
        return sheet.RowsUsed()
            .Skip(1)
            .Select(row => row.Cell(1).GetString())
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .ToList();
    }

    [Fact]
    public async Task Commune_scope_only_receives_its_own_villages_in_sample_rows()
    {
        using var db = CreateDb();
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune1Id };

        using var workbook = await GenerateAsync(db, user);

        VillageCodesInWorkbook(workbook).Should().Equal("019901");
    }

    [Fact]
    public async Task Province_scope_only_receives_villages_of_its_own_province()
    {
        using var db = CreateDb();
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province2Id };

        using var workbook = await GenerateAsync(db, user);

        VillageCodesInWorkbook(workbook).Should().Equal("029901");
    }

    [Fact]
    public async Task Commune_without_any_village_falls_back_to_synthetic_rows_with_explanatory_note()
    {
        using var db = CreateDb();
        db.Regions.Add(new Region
        {
            Id = 41,
            RegionCode = "01444",
            Name = "Xã Bốn",
            LevelType = 2,
            ParentId = TestData.Province1Id,
            IsActive = true,
            RegionType = "Xã",
        });
        db.SaveChanges();
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = 41 };

        using var workbook = await GenerateAsync(db, user);

        VillageCodesInWorkbook(workbook).Should().NotBeEmpty();
        var guideText = string.Join("\n", workbook.Worksheet("Hướng dẫn").RowsUsed().Select(r => r.Cell(1).GetString()));
        guideText.Should().Contain("Chưa có làng nghề nào trong phạm vi quản lý");
    }

    [Fact]
    public async Task Commune_without_regions_in_scope_is_rejected()
    {
        using var db = CreateDb();
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = 999 };

        var act = () => GenerateAsync(db, user);

        await act.Should().ThrowAsync<BusinessException>()
            .WithMessage("*Không tìm thấy xã/phường nào trong phạm vi*");
    }

    [Fact]
    public async Task Null_data_scope_is_rejected_fail_closed()
    {
        using var db = CreateDb();
        var user = new FakeCurrentUserService { DataScope = null };

        var act = () => GenerateAsync(db, user);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*DataScope*");
    }

    [Fact]
    public async Task Unknown_data_scope_is_rejected_fail_closed()
    {
        using var db = CreateDb();
        var user = new FakeCurrentUserService { DataScope = 4 };

        var act = () => GenerateAsync(db, user);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*không hợp lệ*");
    }

    [Fact]
    public async Task Monthly_template_without_config_is_not_found()
    {
        using var db = TestDb.Create();

        var act = () => GenerateAsync(db, new FakeCurrentUserService { DataScope = 1 });

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
