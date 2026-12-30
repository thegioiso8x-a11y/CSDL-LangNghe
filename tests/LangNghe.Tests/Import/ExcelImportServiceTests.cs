using ClosedXML.Excel;
using FluentAssertions;
using LangNghe.Application.Features.Import.Constants;
using LangNghe.Application.Features.Import.Services;
using LangNghe.Application.Features.Village.Services;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Import;

public class ExcelImportServiceTests
{
    private const string TemplateCode = "V1_MINIMAL";

    private static Dictionary<string, string?> ValidRow(
        string villageCode,
        string regionId = "01111",
        string classificationId = "CL1",
        string villageTypeId = "VT1",
        string industryGroupId = "IG1",
        string? outputUnitId = null,
        string? exportCategoryId = null)
        => new()
        {
            ["VillageCode"] = villageCode,
            ["Name"] = "Làng Import",
            ["RegionId"] = regionId,
            ["RecognitionDate"] = "2020-01-15",
            ["RecognitionDecision"] = "QĐ-01/2020",
            ["ClassificationId"] = classificationId,
            ["VillageTypeId"] = villageTypeId,
            ["IndustryGroupId"] = industryGroupId,
            ["Address"] = "Thôn 1",
            ["NeedRestoration"] = "FALSE",
            ["Status"] = "1",
            ["OutputUnitId"] = outputUnitId,
            ["ExportCategoryId"] = exportCategoryId,
        };

    private static async Task<MemoryStream> BuildWorkbookAsync(
        LangNghe.Application.Features.Import.Services.ExcelTemplateService templateService,
        params Dictionary<string, string?>[] rows)
    {
        var configs = await templateService.GetTemplateConfigsAsync(TemplateCode, CancellationToken.None);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Dữ liệu");

        for (var column = 0; column < configs.Count; column++)
        {
            sheet.Cell(1, column + 1).Value = configs[column].ExcelColumnHeader;
        }

        for (var rowIndex = 0; rowIndex < rows.Length; rowIndex++)
        {
            for (var column = 0; column < configs.Count; column++)
            {
                var field = configs[column].FieldName;
                rows[rowIndex].TryGetValue(field, out var value);
                sheet.Cell(rowIndex + 2, column + 1).Value = value ?? string.Empty;
            }
        }

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return await Task.FromResult(stream);
    }

    private static (
        ExcelTemplateService TemplateService,
        ExcelImportService ImportService,
        FakeCurrentUserService User) CreateServices(
        LangNghe.Infrastructure.Persistence.LangNgheDbContext db)
    {
        var user = new FakeCurrentUserService { DataScope = 1 };
        var templateService = new ExcelTemplateService(db, user);
        var importService = new ExcelImportService(
            templateService,
            db,
            user,
            new SpyVillageOwnershipService(),
            new VillageIdentifierGenerator(db),
            NullLogger<ExcelImportService>.Instance);
        return (templateService, importService, user);
    }

    private static async Task<LangNghe.Application.Features.Import.Dtos.ImportResultDto> ImportAsync(
        ExcelTemplateService templateService,
        ExcelImportService importService,
        params Dictionary<string, string?>[] rows)
    {
        using var stream = await BuildWorkbookAsync(templateService, rows);
        return await importService.ImportAsync(stream, "test.xlsx", stream.Length, TemplateCode, "MERGE", CancellationToken.None);
    }

    private static LangNghe.Infrastructure.Persistence.LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);
        TestData.SeedCatalogs(db);
        TestData.SeedImportConfigs(db);
        return db;
    }

    [Fact]
    public async Task Valid_row_is_imported_and_codes_are_resolved_to_ids()
    {
        using var db = CreateDb();
        var (templateService, importService, _) = CreateServices(db);

        var result = await ImportAsync(templateService, importService, ValidRow("019999"));

        result.SuccessRows.Should().Be(1);
        result.ErrorRows.Should().Be(0);
        var village = db.CraftVillages.Single(v => v.VillageCode == "019999");
        village.RegionId.Should().Be(TestData.Commune1Id);
        village.ClassificationId.Should().Be(1);
        village.VillageTypeId.Should().Be(1);
        village.IndustryGroupId.Should().Be(1);
    }

    [Fact]
    public async Task Invalid_foreign_key_code_marks_row_invalid()
    {
        using var db = CreateDb();
        var (templateService, importService, _) = CreateServices(db);

        var result = await ImportAsync(
            templateService,
            importService,
            ValidRow("019999", classificationId: "KHONG_TON_TAI"));

        result.Status.Should().Be(2);
        result.ErrorRows.Should().Be(1);
        db.ImportErrorLogs.Should().Contain(e => e.ErrorCode == "INVALID_FK");
    }

    [Fact]
    public async Task More_than_ten_percent_errors_aborts_import_without_persisting_villages()
    {
        using var db = CreateDb();
        var (templateService, importService, _) = CreateServices(db);
        var before = db.CraftVillages.Count();

        var rows = Enumerable.Range(1, 11)
            .Select(i => i <= 2
                ? ValidRow($"01999{i}", classificationId: "KHONG_TON_TAI")
                : ValidRow($"01999{i}"))
            .ToArray();

        var result = await ImportAsync(templateService, importService, rows);

        result.Status.Should().Be(2);
        db.CraftVillages.Count().Should().Be(before);
    }

    /// <summary>
    /// Ghi nhận semantics hiện tại: ngưỡng lỗi dùng so sánh ">" nên đúng 10% vẫn import tiếp.
    /// </summary>
    [Fact]
    public async Task Exactly_ten_percent_errors_still_imports_valid_rows()
    {
        using var db = CreateDb();
        var (templateService, importService, _) = CreateServices(db);

        var rows = Enumerable.Range(1, 10)
            .Select(i => i == 1
                ? ValidRow($"01999{i}", classificationId: "KHONG_TON_TAI")
                : ValidRow($"01999{i}"))
            .ToArray();

        var result = await ImportAsync(templateService, importService, rows);

        result.Status.Should().Be(1);
        result.ErrorRows.Should().Be(1);
        result.SuccessRows.Should().Be(9);
    }

    [Fact]
    public async Task DataScope3_row_with_other_commune_is_rejected()
    {
        using var db = CreateDb();
        var (templateService, importService, user) = CreateServices(db);
        user.DataScope = 3;
        user.RegionId = TestData.Commune1Id;

        var result = await ImportAsync(
            templateService,
            importService,
            ValidRow("019999", regionId: "01222"));

        result.Status.Should().Be(2);
        db.ImportErrorLogs.Should().Contain(e => e.ErrorMessage.Contains("không thuộc xã/phường quản lý"));
    }

    [Fact]
    public async Task DataScope2_row_with_wrong_province_prefix_is_rejected()
    {
        using var db = CreateDb();
        var (templateService, importService, user) = CreateServices(db);
        user.DataScope = 2;
        user.RegionId = TestData.Province1Id;

        var result = await ImportAsync(
            templateService,
            importService,
            ValidRow("029999", regionId: "01111"));

        result.Status.Should().Be(2);
        db.ImportErrorLogs.Should().Contain(e => e.ErrorMessage.Contains("không thuộc thẩm quyền quản lý"));
    }

    [Fact]
    public async Task DataScope2_row_with_destination_region_in_other_province_is_rejected()
    {
        using var db = CreateDb();
        var (templateService, importService, user) = CreateServices(db);
        user.DataScope = 2;
        user.RegionId = TestData.Province1Id;

        var result = await ImportAsync(
            templateService,
            importService,
            ValidRow("019999", regionId: "02111"));

        result.Status.Should().Be(2);
        db.ImportErrorLogs.Should().Contain(e => e.ErrorMessage.Contains("không thuộc tỉnh quản lý"));
    }

    [Fact]
    public async Task Null_data_scope_is_rejected_fail_closed()
    {
        using var db = CreateDb();
        var (templateService, importService, user) = CreateServices(db);
        user.DataScope = null;
        user.RegionId = null;
        var before = db.CraftVillages.Count();

        var act = async () => await ImportAsync(
            templateService,
            importService,
            ValidRow("029999", regionId: "02111"));

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*DataScope*");
        db.CraftVillages.Count().Should().Be(before);
    }

    [Fact]
    public async Task Invalid_output_unit_id_is_rejected_instead_of_throwing_fk_exception()
    {
        using var db = CreateDb();
        var (templateService, importService, _) = CreateServices(db);

        var result = await ImportAsync(
            templateService,
            importService,
            ValidRow("019999", outputUnitId: "999999"));

        result.Status.Should().Be(2);
        db.ImportErrorLogs.Should().Contain(e => e.ErrorCode == "INVALID_FK" && e.ColumnName == "Đơn vị tính");
    }

    [Fact]
    public async Task Invalid_export_category_id_is_rejected_instead_of_throwing_fk_exception()
    {
        using var db = CreateDb();
        var (templateService, importService, _) = CreateServices(db);

        var result = await ImportAsync(
            templateService,
            importService,
            ValidRow("019999", exportCategoryId: "999999"));

        result.Status.Should().Be(2);
        db.ImportErrorLogs.Should().Contain(e => e.ErrorCode == "INVALID_FK" && e.ColumnName == "Nhóm mặt hàng xuất khẩu");
    }

    [Fact]
    public async Task Valid_output_unit_and_export_category_ids_are_accepted()
    {
        using var db = CreateDb();
        var (templateService, importService, _) = CreateServices(db);

        var result = await ImportAsync(
            templateService,
            importService,
            ValidRow("019999", outputUnitId: "1", exportCategoryId: "1"));

        result.Status.Should().Be(1);
        result.SuccessRows.Should().Be(1);
    }

    [Fact]
    public async Task File_with_non_excel_content_throws_business_exception()
    {
        using var db = CreateDb();
        var (_, importService, _) = CreateServices(db);

        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("day khong phai file excel"));

        var act = async () => await importService.ImportAsync(
            stream, "broken.xlsx", stream.Length, TemplateCode, "MERGE", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*không hợp lệ*");
    }

    [Fact]
    public async Task Truncated_xlsx_file_throws_business_exception()
    {
        using var db = CreateDb();
        var (templateService, importService, _) = CreateServices(db);

        using var workbook = await BuildWorkbookAsync(templateService, ValidRow("019999"));
        var bytes = workbook.ToArray();
        using var stream = new MemoryStream(bytes[..(bytes.Length / 2)]);

        var act = async () => await importService.ImportAsync(
            stream, "truncated.xlsx", stream.Length, TemplateCode, "MERGE", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*không hợp lệ*");
    }

    [Fact]
    public async Task Xlsx_with_corrupted_sheet_xml_throws_business_exception()
    {
        using var db = CreateDb();
        var (templateService, importService, _) = CreateServices(db);

        using var workbook = await BuildWorkbookAsync(templateService, ValidRow("019999"));
        var validBytes = workbook.ToArray();
        using var source = new System.IO.Compression.ZipArchive(new MemoryStream(validBytes), System.IO.Compression.ZipArchiveMode.Read);
        using var corrupted = new MemoryStream();
        using (var target = new System.IO.Compression.ZipArchive(corrupted, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var entry in source.Entries)
            {
                var newEntry = target.CreateEntry(entry.FullName);
                using var output = newEntry.Open();
                if (entry.FullName.EndsWith("sheet1.xml"))
                {
                    var garbage = System.Text.Encoding.UTF8.GetBytes("<worksheet><sheetData><row>");
                    output.Write(garbage, 0, garbage.Length);
                }
                else
                {
                    using var input = entry.Open();
                    input.CopyTo(output);
                }
            }
        }
        corrupted.Position = 0;

        var act = async () => await importService.ImportAsync(
            corrupted, "corrupted-xml.xlsx", corrupted.Length, TemplateCode, "MERGE", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*không hợp lệ*");
    }
    [Fact]
    public async Task Unknown_data_scope_is_rejected_fail_closed()
    {
        using var db = CreateDb();
        var (templateService, importService, user) = CreateServices(db);
        user.DataScope = 4;
        user.RegionId = null;
        var before = db.CraftVillages.Count();

        var act = async () => await ImportAsync(
            templateService,
            importService,
            ValidRow("029999", regionId: "02111"));

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*không hợp lệ*");
        db.CraftVillages.Count().Should().Be(before);
    }

    [Fact]
    public async Task File_without_valid_rows_is_reported_as_failed_and_batch_is_persisted()
    {
        using var db = CreateDb();
        var (templateService, importService, _) = CreateServices(db);

        using var stream = await BuildWorkbookAsync(templateService);
        var result = await importService.ImportAsync(
            stream, "empty.xlsx", stream.Length, TemplateCode, "MERGE", CancellationToken.None);

        result.Status.Should().Be(2);
        result.Message.Should().Contain("không có dữ liệu hợp lệ");

        var history = db.ImportHistories.Single(h => h.Id == result.BatchId);
        history.Status.Should().Be(2);
        history.ErrorSummary.Should().Contain("không có dữ liệu hợp lệ");
        history.CompletedAt.Should().NotBeNull();
    }
    [Fact]
    public async Task Import_stores_sha256_file_hash_on_history()
    {
        using var db = CreateDb();
        var (templateService, importService, _) = CreateServices(db);

        using var stream = await BuildWorkbookAsync(templateService, ValidRow("019999"));
        var bytes = stream.ToArray();
        using var importStream = new MemoryStream(bytes);

        var result = await importService.ImportAsync(
            importStream, "hash.xlsx", bytes.Length, TemplateCode, "MERGE", CancellationToken.None);

        var expected = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
        var history = db.ImportHistories.Single(h => h.Id == result.BatchId);
        history.FileHash.Should().Be(expected);
        history.FileHash.Should().HaveLength(64);
        history.FileHash.Should().MatchRegex("^[0-9a-f]{64}$");
    }

    [Fact]
    public async Task Import_hash_is_computed_before_parsing_so_rows_are_still_imported()
    {
        using var db = CreateDb();
        var (templateService, importService, _) = CreateServices(db);

        using var stream = await BuildWorkbookAsync(templateService, ValidRow("019998"));
        var bytes = stream.ToArray();
        using var importStream = new MemoryStream(bytes);

        var result = await importService.ImportAsync(
            importStream, "hash2.xlsx", bytes.Length, TemplateCode, "MERGE", CancellationToken.None);

        result.Status.Should().Be(1);
        result.SuccessRows.Should().Be(1);
        db.CraftVillages.Should().Contain(v => v.VillageCode == "019998");
    }
}
