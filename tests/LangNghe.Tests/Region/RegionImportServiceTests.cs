using ClosedXML.Excel;
using FluentAssertions;
using LangNghe.Application.Features.Import.Constants;
using LangNghe.Application.Features.Region.Services;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Infrastructure.Persistence;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Regions;

public class RegionImportServiceTests
{
    private static readonly string[] Headers = ["TT", "maTinh", "tenTinh", "maXa", "tenXa"];

    private static LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedRegions(db);
        return db;
    }

    private static RegionImportService CreateService(LangNgheDbContext db, FakeCurrentUserService? user = null)
        => new(db, user ?? new FakeCurrentUserService { DataScope = 1 });

    private static MemoryStream BuildWorkbook(params string?[][] rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("DS Xa_2026");
        for (var i = 0; i < Headers.Length; i++)
            sheet.Cell(1, i + 1).Value = Headers[i];

        for (var r = 0; r < rows.Length; r++)
            for (var c = 0; c < Headers.Length; c++)
                sheet.Cell(r + 2, c + 1).Value = rows[r][c] ?? string.Empty;

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }

    private static string?[] Row(string tt, string maTinh, string tenTinh, string maXa, string tenXa)
        => [tt, maTinh, tenTinh, maXa, tenXa];

    [Fact]
    public async Task Preview_normalizes_maTinh_and_maXa_with_pad_left()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(Row("1", "1", "Tỉnh Một", "4", "Xã Bốn"));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.TotalRows.Should().Be(1);
        preview.ValidRows.Should().Be(1);
        preview.Rows[0].MaTinh.Should().Be("01");
        preview.Rows[0].MaXa.Should().Be("00004");
    }

    [Fact]
    public async Task Import_upsert_two_phases_creates_province_before_commune()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(
            Row("1", "3", "Tỉnh Ba", "4", "Xã Bốn"),
            Row("2", "3", "Tỉnh Ba", "5", "Xã Năm"));

        var result = await CreateService(db).ImportAsync(
            stream, "dsxa.xlsx", stream.Length, ImportMode.UPSERT, CancellationToken.None);

        result.TotalRows.Should().Be(2);
        result.ErrorRows.Should().Be(0);
        result.InsertedRows.Should().Be(3);

        var province = db.Regions.Single(r => r.RegionCode == "03");
        province.LevelType.Should().Be(1);
        province.ParentId.Should().BeNull();
        province.IsActive.Should().BeTrue();

        var communes = db.Regions.Where(r => r.RegionCode == "00004" || r.RegionCode == "00005").ToList();
        communes.Should().HaveCount(2);
        communes.Should().OnlyContain(c => c.LevelType == 2 && c.ParentId == province.Id && c.IsActive);
    }

    [Fact]
    public async Task Import_upsert_updates_existing_region()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(Row("1", "1", "Tỉnh Một (mới)", "01111", "Xã Một (mới)"));

        var result = await CreateService(db).ImportAsync(
            stream, "dsxa.xlsx", stream.Length, ImportMode.UPSERT, CancellationToken.None);

        result.UpdatedRows.Should().Be(2);
        db.Regions.Single(r => r.RegionCode == "01").Name.Should().Be("Tỉnh Một (mới)");
        var commune = db.Regions.Single(r => r.RegionCode == "01111");
        commune.Name.Should().Be("Xã Một (mới)");
        commune.ParentId.Should().Be(TestData.Province1Id);
    }

    [Fact]
    public async Task Import_above_ten_percent_errors_throws_and_writes_nothing()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(
            Row("1", "3", "Tỉnh Ba", "00004", "Xã Bốn"),
            Row("2", "3", "Tỉnh Ba", "00005", "Xã Năm"),
            Row("3", "3", "Tỉnh Ba", "00006", ""));

        var act = () => CreateService(db).ImportAsync(
            stream, "dsxa.xlsx", stream.Length, ImportMode.UPSERT, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*10%*");
        db.Regions.Any(r => r.RegionCode == "03" || r.RegionCode == "00004").Should().BeFalse();
    }

    [Fact]
    public async Task Preview_non_tw_scope_is_fail_closed()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(Row("1", "3", "Tỉnh Ba", "4", "Xã Bốn"));
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };

        var act = () => CreateService(db, user).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*DataScope = 1*");
    }

    [Fact]
    public async Task Preview_null_scope_is_fail_closed()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(Row("1", "3", "Tỉnh Ba", "4", "Xã Bốn"));
        var user = new FakeCurrentUserService { DataScope = null };

        var act = () => CreateService(db, user).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Không xác định được phạm vi dữ liệu*");
    }

    [Fact]
    public async Task Preview_rejects_duplicate_maXa()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(
            Row("1", "3", "Tỉnh Ba", "4", "Xã Bốn"),
            Row("2", "3", "Tỉnh Ba", "4", "Xã Bốn 2"));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.UPSERT, CancellationToken.None);

        preview.ErrorRows.Should().Be(1);
        preview.Rows[1].Errors.Should().Contain(e => e.Contains("trùng"));
    }
}
