using ClosedXML.Excel;
using FluentAssertions;
using LangNghe.Application.Features.Import.Constants;
using LangNghe.Application.Features.User.Services;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Infrastructure.Persistence;
using LangNghe.Tests.TestSupport;
using DomainUser = LangNghe.Domain.Entities.User;

namespace LangNghe.Tests.Users;

public class UserImportServiceTests
{
    private static readonly string[] Headers =
        ["Username", "Password", "FullName", "Email", "Phone", "DataScope", "RegionCode", "RoleCodes"];

    private const int TwRoleId = 9;
    private const int ProvinceRoleId = 10;
    private const int CommuneRoleId = 11;

    private static LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);
        db.Roles.AddRange(
            new Role { Id = TwRoleId, Code = "ADMIN_TW", Name = "Quản trị TW", Level = 1, IsActive = true },
            new Role { Id = ProvinceRoleId, Code = "SO_NN", Name = "Sở NN", Level = 2, IsActive = true },
            new Role { Id = CommuneRoleId, Code = "XA_CB", Name = "Cán bộ xã", Level = 3, IsActive = true });
        db.SaveChanges();
        return db;
    }

    private static UserImportService CreateService(LangNgheDbContext db, FakeCurrentUserService? user = null)
        => new(db, new FakePasswordHasher(), user ?? new FakeCurrentUserService { DataScope = 1 });

    private static string[] Row(
        string username,
        string password = "Password123",
        string dataScope = "3",
        string regionCode = "01111",
        string roleCodes = "XA_CB",
        string fullName = "",
        string email = "",
        string phone = "")
        => [username, password, fullName, email, phone, dataScope, regionCode, roleCodes];

    private static MemoryStream BuildWorkbook(params string[][] rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Users");
        for (var i = 0; i < Headers.Length; i++)
            sheet.Cell(1, i + 1).Value = Headers[i];

        for (var r = 0; r < rows.Length; r++)
            for (var c = 0; c < Headers.Length; c++)
                sheet.Cell(r + 2, c + 1).Value = rows[r][c];

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }

    [Fact]
    public async Task Preview_valid_row_passes()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(Row("new_user"));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.TotalRows.Should().Be(1);
        preview.ValidRows.Should().Be(1);
        preview.ErrorRows.Should().Be(0);
        preview.Rows[0].IsValid.Should().BeTrue();
        preview.Rows[0].DataScope.Should().Be("Xã");
    }

    [Fact]
    public async Task Preview_reports_weak_password()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(Row("new_user", password: "abc"));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.ValidRows.Should().Be(0);
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("Password"));
    }

    [Fact]
    public async Task Preview_reports_duplicate_username_in_file()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(Row("dup_user"), Row("dup_user"));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.ErrorRows.Should().Be(1);
        preview.Rows[1].Errors.Should().Contain(e => e.Contains("trùng"));
    }

    [Fact]
    public async Task Preview_requires_region_for_province_or_commune_scope()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(Row("province_user", dataScope: "2", regionCode: "", roleCodes: "SO_NN"));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.Rows[0].Errors.Should().Contain(e => e.Contains("RegionCode bắt buộc"));
    }

    [Fact]
    public async Task Preview_rejects_unknown_region_and_role()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(Row("bad_refs", regionCode: "99999", roleCodes: "KHONG_CO"));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.Rows[0].Errors.Should().Contain(e => e.Contains("RegionCode không tồn tại"));
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("RoleCode không tồn tại"));
    }

    [Fact]
    public async Task Preview_rejects_invalid_data_scope_email_and_phone()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(Row("bad_fields", dataScope: "4", email: "not-an-email", phone: "123"));

        var preview = await CreateService(db).PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.Rows[0].Errors.Should().Contain(e => e.Contains("DataScope"));
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("Email không hợp lệ"));
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("Số điện thoại không hợp lệ"));
    }

    [Fact]
    public async Task Import_insert_only_rejects_existing_username()
    {
        using var db = CreateDb();
        db.Users.Add(new DomainUser
        {
            Id = 500,
            Username = "existing",
            PasswordHash = "H:Password123",
            DataScope = 3,
            RegionId = TestData.Commune1Id,
            IsActive = true,
        });
        db.SaveChanges();
        using var stream = BuildWorkbook(Row("existing"));

        var act = () => CreateService(db).ImportAsync(
            stream, "users.xlsx", stream.Length, ImportMode.INSERT_ONLY, skipErrors: false, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*10%*");
    }

    [Fact]
    public async Task Import_update_only_rejects_missing_username()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(Row("ghost_user"));

        var act = () => CreateService(db).ImportAsync(
            stream, "users.xlsx", stream.Length, ImportMode.UPDATE_ONLY, skipErrors: false, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*10%*");
    }

    [Fact]
    public async Task Import_above_ten_percent_errors_throws()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(
            Row("ok_user_1"),
            Row("ok_user_2"),
            Row("bad_user", password: "abc"));

        var act = () => CreateService(db).ImportAsync(
            stream, "users.xlsx", stream.Length, ImportMode.INSERT_ONLY, skipErrors: false, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*10%*");
        db.Users.Any(u => u.Username == "ok_user_1").Should().BeFalse();
    }

    [Fact]
    public async Task Import_skip_errors_imports_valid_rows_and_logs_errors()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(
            Row("ok_user"),
            Row("bad_user", password: "abc"));

        var result = await CreateService(db).ImportAsync(
            stream, "users.xlsx", stream.Length, ImportMode.INSERT_ONLY, skipErrors: true, CancellationToken.None);

        result.TotalRows.Should().Be(2);
        result.ImportedRows.Should().Be(1);
        result.ErrorRows.Should().Be(1);
        db.Users.Any(u => u.Username == "ok_user").Should().BeTrue();
        db.ImportErrorLogs.Should().Contain(e => e.ErrorCode == "USER_IMPORT_VALIDATION");
    }

    [Fact]
    public async Task Import_creates_new_user_with_hashed_password_region_and_roles()
    {
        using var db = CreateDb();
        db.Users.Add(new DomainUser
        {
            Id = 901,
            Username = "creator",
            PasswordHash = "H:x",
            DataScope = 1,
            IsActive = true,
        });
        db.SaveChanges();
        using var stream = BuildWorkbook(Row("new_user", dataScope: "3", regionCode: "01111", roleCodes: "XA_CB"));

        var result = await CreateService(db, new FakeCurrentUserService { UserId = 901, DataScope = 1 }).ImportAsync(
            stream, "users.xlsx", stream.Length, ImportMode.INSERT_ONLY, skipErrors: false, CancellationToken.None);

        result.ImportedRows.Should().Be(1);
        var created = db.Users.Single(u => u.Username == "new_user");
        created.PasswordHash.Should().Be("H:Password123");
        created.MustChangePassword.Should().BeTrue();
        created.DataScope.Should().Be(3);
        created.RegionId.Should().Be(TestData.Commune1Id);
        db.UserRoles.Should().Contain(r => r.UserId == created.Id && r.RoleId == CommuneRoleId);
        db.ImportHistories.Should().Contain(h => h.Status == ImportStatus.Completed);
    }

    [Fact]
    public async Task Import_updates_existing_user_and_replaces_roles()
    {
        using var db = CreateDb();
        db.Users.Add(new DomainUser
        {
            Id = 600,
            Username = "existing",
            PasswordHash = "H:OldPassword1",
            FullName = "Cũ",
            DataScope = 3,
            RegionId = TestData.Commune1Id,
            IsActive = true,
        });
        db.UserRoles.Add(new UserRole { UserId = 600, RoleId = CommuneRoleId, AssignedAt = DateTime.UtcNow });
        db.SaveChanges();
        using var stream = BuildWorkbook(Row(
            "existing", password: "", dataScope: "2", regionCode: "01", roleCodes: "SO_NN", fullName: "Mới"));

        var result = await CreateService(db).ImportAsync(
            stream, "users.xlsx", stream.Length, ImportMode.UPDATE_ONLY, skipErrors: false, CancellationToken.None);

        result.UpdatedRows.Should().Be(1);
        var updated = db.Users.Single(u => u.Id == 600);
        updated.FullName.Should().Be("Mới");
        updated.DataScope.Should().Be(2);
        updated.RegionId.Should().Be(TestData.Province1Id);
        updated.PasswordHash.Should().Be("H:OldPassword1", "không truyền mật khẩu thì giữ nguyên");
        db.UserRoles.Where(r => r.UserId == 600).Select(r => r.RoleId).Should().BeEquivalentTo(new[] { ProvinceRoleId });
    }

    [Fact]
    public async Task Import_empty_file_throws()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook();

        var act = () => CreateService(db).ImportAsync(
            stream, "users.xlsx", stream.Length, ImportMode.UPSERT, skipErrors: false, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*không có dữ liệu*");
    }

    [Fact]
    public async Task Import_invalid_header_throws()
    {
        using var db = CreateDb();
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Users");
        sheet.Cell(1, 1).Value = "SaiHeader";
        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var act = () => CreateService(db).ImportAsync(
            stream, "users.xlsx", stream.Length, ImportMode.UPSERT, skipErrors: false, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Header không hợp lệ*");
    }

    [Fact]
    public async Task Import_unknown_mode_throws()
    {
        using var db = CreateDb();
        using var stream = BuildWorkbook(Row("new_user"));

        var act = () => CreateService(db).PreviewAsync(stream, "MERGE", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Import mode không hợp lệ*");
    }

    [Fact]
    public async Task Preview_rejects_commune_operator_escalating_scope_region_and_role()
    {
        using var db = CreateDb();
        var operatorUser = new FakeCurrentUserService { UserId = 700, DataScope = 3, RegionId = TestData.Commune1Id };
        using var stream = BuildWorkbook(Row(
            "escalated_user", dataScope: "1", regionCode: "02111", roleCodes: "SO_NN"));

        var preview = await CreateService(db, operatorUser)
            .PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.ValidRows.Should().Be(0);
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("phạm vi quản lý cao hơn"));
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("Không được gán vai trò cấp cao hơn"));
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("Địa bàn của người dùng không thuộc phạm vi quản lý"));
    }

    [Fact]
    public async Task Import_commune_operator_cannot_escalate_scope_or_create_user_in_other_region()
    {
        using var db = CreateDb();
        var operatorUser = new FakeCurrentUserService { UserId = 700, DataScope = 3, RegionId = TestData.Commune1Id };
        using var stream = BuildWorkbook(Row(
            "escalated_user", dataScope: "1", regionCode: "02111", roleCodes: "SO_NN"));

        var act = () => CreateService(db, operatorUser).ImportAsync(
            stream, "users.xlsx", stream.Length, ImportMode.INSERT_ONLY, skipErrors: false, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*10%*");
        db.Users.Any(u => u.Username == "escalated_user").Should().BeFalse();
    }

    [Fact]
    public async Task Preview_commune_operator_cannot_create_user_in_other_commune()
    {
        using var db = CreateDb();
        var operatorUser = new FakeCurrentUserService { UserId = 700, DataScope = 3, RegionId = TestData.Commune1Id };
        using var stream = BuildWorkbook(Row("other_commune", dataScope: "3", regionCode: "01222", roleCodes: "XA_CB"));

        var preview = await CreateService(db, operatorUser)
            .PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.ValidRows.Should().Be(0);
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("Địa bàn của người dùng không thuộc phạm vi quản lý"));
    }

    [Fact]
    public async Task Preview_province_operator_cannot_create_user_in_other_province()
    {
        using var db = CreateDb();
        var operatorUser = new FakeCurrentUserService { UserId = 701, DataScope = 2, RegionId = TestData.Province1Id };
        using var stream = BuildWorkbook(Row("other_province", dataScope: "3", regionCode: "02111", roleCodes: "XA_CB"));

        var preview = await CreateService(db, operatorUser)
            .PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.ValidRows.Should().Be(0);
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("Địa bàn của người dùng không thuộc phạm vi quản lý"));
    }

    [Fact]
    public async Task Preview_commune_operator_cannot_assign_province_role()
    {
        using var db = CreateDb();
        var operatorUser = new FakeCurrentUserService { UserId = 700, DataScope = 3, RegionId = TestData.Commune1Id };
        using var stream = BuildWorkbook(Row("own_commune", dataScope: "3", regionCode: "01111", roleCodes: "SO_NN"));

        var preview = await CreateService(db, operatorUser)
            .PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.ValidRows.Should().Be(0);
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("Không được gán vai trò cấp cao hơn"));
    }

    [Fact]
    public async Task Preview_province_operator_cannot_assign_tw_role()
    {
        using var db = CreateDb();
        var operatorUser = new FakeCurrentUserService { UserId = 701, DataScope = 2, RegionId = TestData.Province1Id };
        using var stream = BuildWorkbook(Row("own_province", dataScope: "3", regionCode: "01111", roleCodes: "ADMIN_TW"));

        var preview = await CreateService(db, operatorUser)
            .PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.ValidRows.Should().Be(0);
        preview.Rows[0].Errors.Should().Contain(e => e.Contains("Không được gán vai trò cấp cao hơn"));
    }

    [Fact]
    public async Task Preview_province_operator_can_create_commune_user_in_own_province()
    {
        using var db = CreateDb();
        var operatorUser = new FakeCurrentUserService { UserId = 701, DataScope = 2, RegionId = TestData.Province1Id };
        using var stream = BuildWorkbook(Row("own_province_user", dataScope: "3", regionCode: "01111", roleCodes: "XA_CB"));

        var preview = await CreateService(db, operatorUser)
            .PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.ValidRows.Should().Be(1);
    }

    [Fact]
    public async Task Preview_commune_operator_can_create_own_commune_user()
    {
        using var db = CreateDb();
        var operatorUser = new FakeCurrentUserService { UserId = 700, DataScope = 3, RegionId = TestData.Commune1Id };
        using var stream = BuildWorkbook(Row("own_commune_user", dataScope: "3", regionCode: "01111", roleCodes: "XA_CB"));

        var preview = await CreateService(db, operatorUser)
            .PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        preview.ValidRows.Should().Be(1);
    }

    [Fact]
    public async Task Preview_operator_without_region_is_fail_closed()
    {
        using var db = CreateDb();
        var operatorUser = new FakeCurrentUserService { UserId = 701, DataScope = 2, RegionId = null };
        using var stream = BuildWorkbook(Row("any_user"));

        var act = () => CreateService(db, operatorUser)
            .PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*chưa được gán địa bàn*");
    }

    [Fact]
    public async Task Preview_operator_with_null_scope_is_fail_closed()
    {
        using var db = CreateDb();
        var operatorUser = new FakeCurrentUserService { UserId = 701, DataScope = null };
        using var stream = BuildWorkbook(Row("any_user"));

        var act = () => CreateService(db, operatorUser)
            .PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Không xác định được phạm vi dữ liệu*");
    }

    [Fact]
    public async Task Preview_operator_with_unknown_scope_is_fail_closed()
    {
        using var db = CreateDb();
        var operatorUser = new FakeCurrentUserService { UserId = 701, DataScope = 4 };
        using var stream = BuildWorkbook(Row("any_user"));

        var act = () => CreateService(db, operatorUser)
            .PreviewAsync(stream, ImportMode.INSERT_ONLY, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Phạm vi dữ liệu (DataScope) không hợp lệ*");
    }
}
