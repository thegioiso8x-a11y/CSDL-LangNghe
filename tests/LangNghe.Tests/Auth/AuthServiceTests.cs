using FluentAssertions;
using LangNghe.Application.Features.Auth.DTOs;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Infrastructure.Persistence;
using LangNghe.Infrastructure.Services;
using LangNghe.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using DomainUser = LangNghe.Domain.Entities.User;

namespace LangNghe.Tests.Auth;

public class AuthServiceTests
{
    private const int UserId = 400;

    private static LangNgheDbContext CreateDb(byte dataScope = 3, bool isActive = true, int? regionId = 11)
    {
        var db = TestDb.Create();
        db.Users.Add(new DomainUser
        {
            Id = UserId,
            Username = "tester",
            PasswordHash = "H:Correct123",
            FullName = "Người Kiểm Thử",
            DataScope = dataScope,
            RegionId = regionId,
            IsActive = isActive,
        });
        db.SaveChanges();
        return db;
    }

    private static AuthService CreateService(
        LangNgheDbContext db,
        FakeCaptchaService? captcha = null,
        FakeJwtTokenService? jwt = null)
        => new(db, new FakePasswordHasher(), jwt ?? new FakeJwtTokenService(), captcha ?? new FakeCaptchaService(),
            new FakeDateTimeProvider(), NullLogger<AuthService>.Instance);

    private static LoginRequestDto LoginDto(string password = "Correct123")
        => new() { Username = "tester", Password = password, CaptchaId = "c1", CaptchaAnswer = "2" };

    // ===== Login =====

    [Fact]
    public async Task Login_with_wrong_captcha_is_rejected()
    {
        using var db = CreateDb();
        var captcha = new FakeCaptchaService { IsValid = false };

        var act = () => CreateService(db, captcha).LoginAsync(LoginDto(), "127.0.0.1", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Xác thực kéo ghép*");
    }

    [Fact]
    public async Task Login_unknown_username_is_rejected_generically()
    {
        using var db = CreateDb();
        var dto = new LoginRequestDto { Username = "khong_ton_tai", Password = "whatever", CaptchaId = "c", CaptchaAnswer = "1" };

        var act = () => CreateService(db).LoginAsync(dto, "127.0.0.1", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*không đúng*");
    }

    [Fact]
    public async Task Login_inactive_account_is_rejected()
    {
        using var db = CreateDb(isActive: false);

        var act = () => CreateService(db).LoginAsync(LoginDto(), "127.0.0.1", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*bị khóa*");
    }

    [Fact]
    public async Task Login_locked_account_is_rejected_with_lock_time()
    {
        using var db = CreateDb();
        var user = db.Users.Single(u => u.Id == UserId);
        user.LockedUntil = FakeDateTimeProvider.FixedUtc.AddMinutes(10);
        db.SaveChanges();

        var act = () => CreateService(db).LoginAsync(LoginDto(), "127.0.0.1", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*khóa đến*");
    }

    [Fact]
    public async Task Login_wrong_password_increments_failed_count()
    {
        using var db = CreateDb();

        var act = () => CreateService(db).LoginAsync(LoginDto("WrongPassword1"), "127.0.0.1", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*không đúng*");
        db.Users.Single(u => u.Id == UserId).FailedLoginCount.Should().Be(1);
    }

    [Fact]
    public async Task Login_five_wrong_passwords_locks_account_for_fifteen_minutes()
    {
        using var db = CreateDb();
        var service = CreateService(db);

        for (var i = 0; i < 5; i++)
        {
            var attempt = () => service.LoginAsync(LoginDto("WrongPassword1"), "127.0.0.1", CancellationToken.None);
            await attempt.Should().ThrowAsync<BusinessException>();
        }

        var user = db.Users.Single(u => u.Id == UserId);
        user.FailedLoginCount.Should().Be(0);
        user.LockedUntil.Should().Be(FakeDateTimeProvider.FixedUtc.AddMinutes(15));

        var lockedAttempt = () => service.LoginAsync(LoginDto(), "127.0.0.1", CancellationToken.None);
        await lockedAttempt.Should().ThrowAsync<BusinessException>().WithMessage("*khóa đến*");
    }

    [Fact]
    public async Task Login_success_resets_counters_issues_tokens_and_stores_refresh_token()
    {
        using var db = CreateDb();
        var user = db.Users.Single(u => u.Id == UserId);
        user.FailedLoginCount = 3;
        db.SaveChanges();

        var response = await CreateService(db).LoginAsync(LoginDto(), "10.0.0.5", CancellationToken.None);

        response.AccessToken.Should().NotBeNullOrWhiteSpace();
        response.RefreshToken.Should().NotBeNullOrWhiteSpace();
        response.User.Id.Should().Be(UserId);
        response.User.DataScope.Should().Be(3);

        var saved = db.Users.Single(u => u.Id == UserId);
        saved.FailedLoginCount.Should().Be(0);
        saved.LockedUntil.Should().BeNull();
        saved.LastLoginAt.Should().Be(FakeDateTimeProvider.FixedUtc);
        saved.LastLoginIp.Should().Be("10.0.0.5");

        db.RefreshTokens.Should().ContainSingle(t => t.UserId == UserId && t.Token == response.RefreshToken);
    }

    // ===== Refresh =====

    private static RefreshToken SeedRefreshToken(
        LangNgheDbContext db,
        string token = "old-refresh",
        DateTime? expiresAt = null,
        DateTime? revokedAt = null,
        int userId = UserId)
    {
        var entity = new RefreshToken
        {
            UserId = userId,
            Token = token,
            ExpiresAt = expiresAt ?? FakeDateTimeProvider.FixedUtc.AddDays(1),
            RevokedAt = revokedAt,
            CreatedAt = FakeDateTimeProvider.FixedUtc.AddDays(-1),
        };
        db.RefreshTokens.Add(entity);
        db.SaveChanges();
        return entity;
    }

    [Fact]
    public async Task Refresh_valid_token_rotates_and_revokes_old_token()
    {
        using var db = CreateDb();
        var old = SeedRefreshToken(db);

        var response = await CreateService(db).RefreshAsync("old-refresh", "10.0.0.6", CancellationToken.None);

        var rotated = db.RefreshTokens.Single(t => t.Id == old.Id);
        rotated.RevokedAt.Should().Be(FakeDateTimeProvider.FixedUtc);
        rotated.RevokedByIp.Should().Be("10.0.0.6");
        rotated.ReplacedBy.Should().Be(response.RefreshToken);
        db.RefreshTokens.Should().Contain(t => t.Token == response.RefreshToken && t.UserId == UserId);
    }

    [Fact]
    public async Task Refresh_revoked_token_is_rejected()
    {
        using var db = CreateDb();
        SeedRefreshToken(db, revokedAt: FakeDateTimeProvider.FixedUtc.AddHours(-1));

        var act = () => CreateService(db).RefreshAsync("old-refresh", "ip", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*không hợp lệ hoặc đã hết hạn*");
    }

    [Fact]
    public async Task Refresh_expired_token_is_rejected()
    {
        using var db = CreateDb();
        SeedRefreshToken(db, expiresAt: FakeDateTimeProvider.FixedUtc.AddMinutes(-1));

        var act = () => CreateService(db).RefreshAsync("old-refresh", "ip", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*hết hạn*");
    }

    [Fact]
    public async Task Refresh_unknown_token_is_rejected()
    {
        using var db = CreateDb();

        var act = () => CreateService(db).RefreshAsync("khong-ton-tai", "ip", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task Refresh_token_of_inactive_user_is_rejected()
    {
        using var db = CreateDb(isActive: false);
        SeedRefreshToken(db);

        var act = () => CreateService(db).RefreshAsync("old-refresh", "ip", CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*bị khóa*");
    }

    // ===== Revoke =====

    [Fact]
    public async Task Revoke_marks_token_as_revoked()
    {
        using var db = CreateDb();
        var token = SeedRefreshToken(db);

        await CreateService(db).RevokeAsync("old-refresh", "10.0.0.7", CancellationToken.None);

        var revoked = db.RefreshTokens.Single(t => t.Id == token.Id);
        revoked.RevokedAt.Should().Be(FakeDateTimeProvider.FixedUtc);
        revoked.RevokedByIp.Should().Be("10.0.0.7");
    }

    [Fact]
    public async Task Revoke_missing_token_returns_not_found()
    {
        using var db = CreateDb();

        var act = () => CreateService(db).RevokeAsync("khong-ton-tai", "ip", CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ===== ChangePassword =====
    // Lưu ý: nhánh thành công dùng ExecuteUpdateAsync nên không chạy được trên provider InMemory;
    // chỉ kiểm thử các nhánh validate trước khi ghi dữ liệu.

    [Fact]
    public async Task ChangePassword_with_wrong_old_password_is_rejected()
    {
        using var db = CreateDb();

        var act = () => CreateService(db).ChangePasswordAsync(
            UserId,
            new ChangePasswordRequestDto { OldPassword = "SaiMatKhau1", NewPassword = "NewPassword1", ConfirmPassword = "NewPassword1" },
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Mật khẩu cũ không đúng*");
        db.Users.Single(u => u.Id == UserId).PasswordHash.Should().Be("H:Correct123");
    }

    [Fact]
    public async Task ChangePassword_for_missing_user_returns_not_found()
    {
        using var db = CreateDb();

        var act = () => CreateService(db).ChangePasswordAsync(
            999_999,
            new ChangePasswordRequestDto { OldPassword = "Correct123", NewPassword = "NewPassword1", ConfirmPassword = "NewPassword1" },
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
