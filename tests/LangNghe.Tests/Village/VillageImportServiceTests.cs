using ClosedXML.Excel;
using FluentAssertions;
using LangNghe.Application.Features.Import.Constants;
using LangNghe.Application.Features.Village.Services;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Infrastructure.Persistence;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Village;

public class VillageImportServiceTests
{
    private static readonly string[] Headers =
        ["Ma lang nghe", "Ten lang nghe", "Ma xa", "DFDS", "Quyet dinh", "Phan loai", "Loai hinh", "Nhom nganh", "Dia chi", "Can phuc hoi", "Trang thai"];

    private static LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);
        TestData.SeedCatalogs(db);
        // Phân loại "Nghề" (Id=2) và Loại hình LNTT để test resolve theo code.
        db.Classifications.Add(new Classification { Id = 2, Code = "NGHE", Name = "Nghề", SortOrder = 2 });
        db.VillageTypes.Add(new VillageType { Id = 2, Code = "LNTT", Name = "Làng nghề truyền thống", IsTraditional = true, IsActive = true });
        db.SaveChanges();
        return db;
    }

    private static VillageImportService CreateService(LangNgheDbContext db, FakeCurrentUserService? user = null)
        => new(db, user ?? new FakeCurrentUserService { DataScope = 1 }, new SpyVillageOwnershipService(), new VillageIdentifierGenerator(db));

    private static string?[] Row(
        string villageCode,
        string? name = "Làng nghề mẫu",
        string region = "01111",
        string? dfds = "2020-01-15",
        string? decision = "000/QĐ-UBND",
        string classification = "1",
        string? villageType = "1",
        string industryGroup = "1",
        string? address = "",
        string? needRestoration = "FALSE",
        string? status = "0")
        => [villageCode, name, region, dfds, decision, classification, villageType, industryGroup, address, needRestoration, status];

    private static MemoryStream BuildWorkbook(int headerRow, params string?[][] rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Tong_LangNghe_Nghe");
        if (headerRow == 2)
            sheet.Cell(1, 1).Value = "DANH SÁCH LÀNG NGHỀ";

        for (var i = 0; i < Headers.Length; i++)
            sheet.Cell(headerRow, i + 1).Value = Headers[i];

        var dataRow = headerRow + 1;
        for (var r = 0; r < rows.Length; r++)
            for (var c = 0; c < Headers.Length; c++)
                sheet.Cell(dataRow + r, c + 1).Value = rows[r][c] ?? string.Empty;

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }

    [Fact]
    public async Task Preview_reads_header_at_row_2()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(2, Row("019905"));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.TotalRows.Should().Be(1);
        preview.ValidRows.Should().Be(1);
        preview.ErrorRows.Should().Be(0);
        preview.Rows[0].VillageCode.Should().Be("019905");
    }

    [Fact]
    public async Task Preview_reads_header_at_row_1_fallback()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(1, Row("019905"));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.TotalRows.Should().Be(1);
        preview.ValidRows.Should().Be(1);
    }

    [Fact]
    public async Task Preview_parses_dfds_yyyy_M_d()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(2, Row("019905", dfds: "2020-1-5"));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.Rows[0].IsValid.Should().BeTrue();
        preview.Rows[0].RecognitionDate.Should().Be("2020-01-05");
    }

    [Fact]
    public async Task Preview_allows_null_village_type_when_classification_is_2()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(2, Row("019905", classification: "2", villageType: null));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.Rows[0].IsValid.Should().BeTrue();
        preview.Rows[0].VillageTypeId.Should().BeNull();
    }

    [Fact]
    public async Task Preview_allows_empty_decision()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(2, Row("019905", decision: ""));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.Rows[0].IsValid.Should().BeTrue();
        preview.Rows[0].RecognitionDecision.Should().BeNull();
    }

    [Fact]
    public async Task Preview_tw_scope_allows_any_region()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(2, Row("029905", region: "02111"));
        var user = new FakeCurrentUserService { DataScope = 1 };

        var preview = await CreateService(db, user).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.ValidRows.Should().Be(1);
    }

    [Fact]
    public async Task Preview_province_scope_accepts_own_province()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(2, Row("019905", region: "01111"));
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };

        var preview = await CreateService(db, user).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.ValidRows.Should().Be(1);
    }

    [Fact]
    public async Task Preview_province_scope_rejects_other_province()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(2, Row("029905", region: "02111"));
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };

        var preview = await CreateService(db, user).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.ValidRows.Should().Be(0);
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("thuộc tỉnh"));
    }

    [Fact]
    public async Task Preview_commune_scope_accepts_own_commune()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(2, Row("019905", region: "01111"));
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune1Id };

        var preview = await CreateService(db, user).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.ValidRows.Should().Be(1);
    }

    [Fact]
    public async Task Preview_commune_scope_rejects_other_commune()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(2, Row("019905", region: "01222"));
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune1Id };

        var preview = await CreateService(db, user).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.ValidRows.Should().Be(0);
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("xã mình quản lý"));
    }

    [Fact]
    public async Task Preview_null_scope_is_fail_closed()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(2, Row("019905"));
        var user = new FakeCurrentUserService { DataScope = null };

        var act = () => CreateService(db, user).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Không xác định được phạm vi dữ liệu*");
    }

    [Fact]
    public async Task Preview_unknown_scope_is_fail_closed()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(2, Row("019905"));
        var user = new FakeCurrentUserService { DataScope = 4 };

        var act = () => CreateService(db, user).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Phạm vi dữ liệu (DataScope) không hợp lệ*");
    }

    [Fact]
    public async Task Preview_short_village_code_under_province_scope_reports_error_without_throwing()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(2, Row("1", region: "01111"));
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };

        var preview = await CreateService(db, user).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.TotalRows.Should().Be(1);
        preview.ErrorRows.Should().Be(1);
        preview.Rows[0].IsValid.Should().BeFalse();
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("Ma lang nghe"));
    }

    [Fact]
    public async Task Import_above_ten_percent_errors_throws_and_writes_nothing()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(
            2,
            Row("019905"),
            Row("019906"),
            Row("019907", name: null));

        var act = () => CreateService(db).ImportAsync(
            stream, "dslangnghe.xlsx", stream.Length, ImportMode.UPSERT, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*10%*");
        db.CraftVillages.Any(v => v.VillageCode == "019905").Should().BeFalse();
        db.ImportHistories.Should().BeEmpty();
    }

    [Fact]
    public async Task Import_upsert_creates_new_village_and_logs_history()
    {
        using var db = CreateDb();
        var user = new FakeCurrentUserService { UserId = 700, DataScope = 1 };
        using var stream = BuildWorkbook(2, Row("019905", name: "Làng nghề nhập mẫu"));

        var result = await CreateService(db, user).ImportAsync(
            stream, "dslangnghe.xlsx", stream.Length, ImportMode.UPSERT, CancellationToken.None);

        result.TotalRows.Should().Be(1);
        result.ImportedRows.Should().Be(1);
        result.ErrorRows.Should().Be(0);
        var created = db.CraftVillages.Single(v => v.VillageCode == "019905");
        created.Name.Should().Be("Làng nghề nhập mẫu");
        created.RegionId.Should().Be(TestData.Commune1Id);
        db.ImportHistories.Should().Contain(h => h.TemplateCode == "DSLANGNGHE" && h.Status == ImportStatus.Completed);
    }

    [Fact]
    public async Task Import_prefers_matching_region_code_over_region_id()
    {
        using var db = CreateDb();
        db.Regions.AddRange(
            new Region { Id = 3, RegionCode = "03", Name = "Tỉnh Ba", LevelType = 1, IsActive = true },
            new Region { Id = 3390, RegionCode = "03999", Name = "Xã Khác", LevelType = 2, ParentId = 3, IsActive = true, RegionType = "Xã" },
            new Region { Id = 3391, RegionCode = "03390", Name = "Xã Đúng", LevelType = 2, ParentId = 3, IsActive = true, RegionType = "Xã" });
        db.SaveChanges();
        using var stream = BuildWorkbook(2, Row("039905", region: "03390"));

        var result = await CreateService(db).ImportAsync(
            stream, "dslangnghe.xlsx", stream.Length, ImportMode.UPSERT, CancellationToken.None);

        result.ImportedRows.Should().Be(1);
        db.CraftVillages.Single(v => v.VillageCode == "039905").RegionId.Should().Be(3391);
    }
}
