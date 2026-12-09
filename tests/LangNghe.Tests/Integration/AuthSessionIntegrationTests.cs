using System.Globalization;
using FluentAssertions;
using LangNghe.Application.Features.Auth.DTOs;
using LangNghe.Application.Features.Auth.Interfaces;
using LangNghe.Application.Features.User.Commands;
using LangNghe.Application.Features.User.Dtos;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using LangNghe.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Internal;
using Microsoft.Extensions.Logging.Abstractions;

namespace LangNghe.Tests.Integration;

/// <summary>
/// Integration test cho luồng Auth / Token / Password chạy trên SQL Server thật
/// (collection fixture + transaction rollback tự động).
/// Chỉ chạy khi đã cấu hình LANGNGHE_TEST_DB.
/// </summary>
[Trait("Category", "Integration")]
[Collection(SqlServerIntegrationCollection.Name)]
public class AuthSessionIntegrationTests : SqlServerIntegrationTestBase, IDisposable
{
    private const string IpAddress = "203.0.113.10";
    private const string OtherIp = "198.51.100.7";
    private const string OldPassword = "OldP@ssw0rd!";
    private const string NewPassword = "NewP@ssw0rd!";

    private readonly IPasswordHasher _passwordHasher = new PasswordHasher();
    private readonly MutableDateTimeProvider _clock = new();
    private readonly MemoryCache _captchaCache = new(new MemoryCacheOptions());

    public AuthSessionIntegrationTests(SqlServerTestFixture fixture) : base(fixture)
    {
    }

    public void Dispose() => _captchaCache.Dispose();

    private AuthService CreateAuthService(ICaptchaService? captcha = null)
        => new(Db,
            _passwordHasher,
            new JwtTokenService(BuildJwtConfiguration()),
            captcha ?? new CaptchaService(_captchaCache),
            _clock,
            NullLogger<AuthService>.Instance);

    private static IConfiguration BuildJwtConfiguration()
        => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "integration-test-secret-key-0123456789abcdef",
                ["Jwt:Issuer"] = "LangNghe.IntegrationTests",
                ["Jwt:Audience"] = "LangNghe.IntegrationTests.Client",
                ["Jwt:AccessTokenMinutes"] = "60",
            })
            .Build();

    private async Task<User> SeedUserAsync(string password = OldPassword, bool isActive = true)
    {
        var user = new User
        {
            Username = SqlServerTestFixture.UniqueCode("it_auth_"),
            PasswordHash = _passwordHasher.Hash(password),
            FullName = "Người Dùng IT Auth",
            DataScope = 3,
            IsActive = isActive,
        };
        Db.Users.Add(user);
        await Db.SaveChangesAsync();
        return user;
    }

    /// <summary>Tạo captcha thật rồi giải đáp án (CaptchaService sinh câu hỏi dạng "a + b = ?" hoặc "a × b = ?").</summary>
    private static LoginRequestDto BuildLoginDto(ICaptchaService captcha, string username, string password)
    {
        var challenge = captcha.Generate();
        return new LoginRequestDto
        {
            Username = username,
            Password = password,
            CaptchaId = challenge.CaptchaId,
            CaptchaAnswer = SolveCaptcha(challenge),
        };
    }

    private static string SolveCaptcha(CaptchaResponseDto challenge)
    {
        var parts = challenge.Question.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var left = int.Parse(parts[0], CultureInfo.InvariantCulture);
        var right = int.Parse(parts[2], CultureInfo.InvariantCulture);
        var result = parts[1] switch
        {
            "+" => left + right,
            "×" => left * right,
            var op => throw new InvalidOperationException($"Toán tử captcha không hỗ trợ: {op}"),
        };
        return result.ToString(CultureInfo.InvariantCulture);
    }

    private Task<RefreshToken> GetStoredTokenAsync(string token)
        => Db.RefreshTokens.AsNoTracking().SingleAsync(t => t.Token == token);

    private Task<User> GetStoredUserAsync(int userId)
        => Db.Users.IgnoreQueryFilters().AsNoTracking().SingleAsync(u => u.Id == userId);

    // ===== Login =====

    [IntegrationFact]
    public async Task Login_success_persists_last_login_and_creates_refresh_token()
    {
        var user = await SeedUserAsync();
        var captcha = new CaptchaService(_captchaCache);
        var service = CreateAuthService(captcha);

        var response = await service.LoginAsync(
            BuildLoginDto(captcha, user.Username, OldPassword), IpAddress, CancellationToken.None);

        response.AccessToken.Should().NotBeNullOrWhiteSpace();
        response.RefreshToken.Should().NotBeNullOrWhiteSpace();
        response.User.Id.Should().Be(user.Id);

        var storedUser = await GetStoredUserAsync(user.Id);
        storedUser.LastLoginAt.Should().Be(_clock.UtcNow);
        storedUser.LastLoginIp.Should().Be(IpAddress);
        storedUser.FailedLoginCount.Should().Be(0);
        storedUser.LockedUntil.Should().BeNull();

        var storedToken = await GetStoredTokenAsync(response.RefreshToken);
        storedToken.UserId.Should().Be(user.Id);
        storedToken.RevokedAt.Should().BeNull();
        storedToken.CreatedByIp.Should().Be(IpAddress);
        storedToken.ExpiresAt.Should().Be(_clock.UtcNow.AddDays(7));
    }

    [IntegrationFact]
    public async Task Login_wrong_password_five_times_locks_account_for_15_minutes()
    {
        var user = await SeedUserAsync();
        var captcha = new CaptchaService(_captchaCache);
        var service = CreateAuthService(captcha);
        var loginStartedAt = _clock.UtcNow;

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            var failed = () => service.LoginAsync(
                BuildLoginDto(captcha, user.Username, "WrongP@ss1"), IpAddress, CancellationToken.None);
            await failed.Should().ThrowAsync<BusinessException>().WithMessage("*không đúng*");
        }

        var afterFourFailures = await GetStoredUserAsync(user.Id);
        afterFourFailures.FailedLoginCount.Should().Be(4);
        afterFourFailures.LockedUntil.Should().BeNull();

        var fifthFailure = () => service.LoginAsync(
            BuildLoginDto(captcha, user.Username, "WrongP@ss1"), IpAddress, CancellationToken.None);
        await fifthFailure.Should().ThrowAsync<BusinessException>().WithMessage("*không đúng*");

        var lockExpiry = loginStartedAt.AddMinutes(15);
        var afterFiveFailures = await GetStoredUserAsync(user.Id);
        afterFiveFailures.LockedUntil.Should().Be(lockExpiry);
        // Hành vi hiện tại của AuthService: khi khóa tài khoản, bộ đếm được reset về 0.
        afterFiveFailures.FailedLoginCount.Should().Be(0);

        // Lần thứ 6 nhập ĐÚNG mật khẩu nhưng tài khoản vẫn đang bị khóa.
        _clock.UtcNow = loginStartedAt.AddMinutes(1);
        var blocked = () => service.LoginAsync(
            BuildLoginDto(captcha, user.Username, OldPassword), IpAddress, CancellationToken.None);
        await blocked.Should().ThrowAsync<BusinessException>().WithMessage("*khóa*");

        // Hết thời hạn khóa -> đăng nhập lại được.
        _clock.UtcNow = lockExpiry.AddSeconds(1);
        var loginAfterUnlock = await service.LoginAsync(
            BuildLoginDto(captcha, user.Username, OldPassword), IpAddress, CancellationToken.None);
        loginAfterUnlock.RefreshToken.Should().NotBeNullOrWhiteSpace();

        var afterUnlock = await GetStoredUserAsync(user.Id);
        afterUnlock.LockedUntil.Should().BeNull();
        afterUnlock.FailedLoginCount.Should().Be(0);
        afterUnlock.LastLoginAt.Should().Be(_clock.UtcNow);
    }

    // ===== Refresh token rotation =====

    [IntegrationFact]
    public async Task Refresh_rotates_token_and_rejects_reuse_of_old_token()
    {
        var user = await SeedUserAsync();
        var captcha = new CaptchaService(_captchaCache);
        var service = CreateAuthService(captcha);

        var login = await service.LoginAsync(
            BuildLoginDto(captcha, user.Username, OldPassword), IpAddress, CancellationToken.None);
        var originalToken = login.RefreshToken;

        _clock.UtcNow = _clock.UtcNow.AddMinutes(1);
        var refreshed = await service.RefreshAsync(originalToken, OtherIp, CancellationToken.None);

        refreshed.RefreshToken.Should().NotBe(originalToken);

        var storedOld = await GetStoredTokenAsync(originalToken);
        storedOld.RevokedAt.Should().Be(_clock.UtcNow);
        storedOld.RevokedByIp.Should().Be(OtherIp);
        storedOld.ReplacedBy.Should().Be(refreshed.RefreshToken);

        var storedNew = await GetStoredTokenAsync(refreshed.RefreshToken);
        storedNew.UserId.Should().Be(user.Id);
        storedNew.RevokedAt.Should().BeNull();
        storedNew.CreatedByIp.Should().Be(OtherIp);
        storedNew.ExpiresAt.Should().Be(_clock.UtcNow.AddDays(7));

        // Token cũ đã xoay vòng không được dùng lại.
        var reuse = () => service.RefreshAsync(originalToken, OtherIp, CancellationToken.None);
        await reuse.Should().ThrowAsync<BusinessException>().WithMessage("*không hợp lệ*");
    }

    [IntegrationFact]
    public async Task Revoke_token_invalidates_session_and_refresh_is_rejected()
    {
        var user = await SeedUserAsync();
        var captcha = new CaptchaService(_captchaCache);
        var service = CreateAuthService(captcha);

        var login = await service.LoginAsync(
            BuildLoginDto(captcha, user.Username, OldPassword), IpAddress, CancellationToken.None);

        _clock.UtcNow = _clock.UtcNow.AddMinutes(2);
        await service.RevokeAsync(login.RefreshToken, OtherIp, CancellationToken.None);

        var stored = await GetStoredTokenAsync(login.RefreshToken);
        stored.RevokedAt.Should().Be(_clock.UtcNow);
        stored.RevokedByIp.Should().Be(OtherIp);

        var refreshAfterRevoke = () => service.RefreshAsync(login.RefreshToken, OtherIp, CancellationToken.None);
        await refreshAfterRevoke.Should().ThrowAsync<BusinessException>().WithMessage("*không hợp lệ*");

        var revokeUnknown = () => service.RevokeAsync("token-khong-ton-tai", OtherIp, CancellationToken.None);
        await revokeUnknown.Should().ThrowAsync<NotFoundException>();
    }

    // ===== Password changes (BCrypt + ExecuteUpdateAsync trên SQL Server) =====

    [IntegrationFact]
    public async Task ChangePassword_updates_bcrypt_hash_and_revokes_active_refresh_tokens()
    {
        var user = await SeedUserAsync();
        var captcha = new CaptchaService(_captchaCache);
        var service = CreateAuthService(captcha);

        var firstSession = await service.LoginAsync(
            BuildLoginDto(captcha, user.Username, OldPassword), IpAddress, CancellationToken.None);
        var secondSession = await service.LoginAsync(
            BuildLoginDto(captcha, user.Username, OldPassword), IpAddress, CancellationToken.None);
        var originalHash = user.PasswordHash;

        _clock.UtcNow = _clock.UtcNow.AddMinutes(3);
        await service.ChangePasswordAsync(user.Id, new ChangePasswordRequestDto
        {
            OldPassword = OldPassword,
            NewPassword = NewPassword,
            ConfirmPassword = NewPassword,
        }, CancellationToken.None);

        var storedUser = await GetStoredUserAsync(user.Id);
        storedUser.PasswordHash.Should().NotBe(originalHash);
        _passwordHasher.Verify(NewPassword, storedUser.PasswordHash).Should().BeTrue();
        _passwordHasher.Verify(OldPassword, storedUser.PasswordHash).Should().BeFalse();
        storedUser.MustChangePassword.Should().BeFalse();

        var sessions = await Db.RefreshTokens.AsNoTracking()
            .Where(t => t.UserId == user.Id)
            .ToListAsync();
        sessions.Should().HaveCount(2);
        sessions.Should().OnlyContain(t => t.RevokedAt != null);
        sessions.Select(t => t.Token).Should().BeEquivalentTo(
            new[] { firstSession.RefreshToken, secondSession.RefreshToken });

        // ExecuteUpdateAsync cập nhật thẳng DB, bỏ qua change tracker:
        // clear tracker để lần đọc kế tiếp nhận RevokedAt mới từ SQL Server.
        Db.ChangeTracker.Clear();

        // Token của phiên cũ không còn dùng được.
        var reuse = () => service.RefreshAsync(firstSession.RefreshToken, OtherIp, CancellationToken.None);
        await reuse.Should().ThrowAsync<BusinessException>().WithMessage("*không hợp lệ*");

        // Đăng nhập bằng mật khẩu mới thành công, mật khẩu cũ bị từ chối.
        var loginWithNewPassword = await service.LoginAsync(
            BuildLoginDto(captcha, user.Username, NewPassword), IpAddress, CancellationToken.None);
        loginWithNewPassword.RefreshToken.Should().NotBeNullOrWhiteSpace();

        var loginWithOldPassword = () => service.LoginAsync(
            BuildLoginDto(captcha, user.Username, OldPassword), IpAddress, CancellationToken.None);
        await loginWithOldPassword.Should().ThrowAsync<BusinessException>().WithMessage("*không đúng*");
    }

    [IntegrationFact]
    public async Task ResetPassword_updates_bcrypt_hash_and_revokes_active_refresh_tokens()
    {
        var user = await SeedUserAsync();
        var captcha = new CaptchaService(_captchaCache);
        var service = CreateAuthService(captcha);

        var firstSession = await service.LoginAsync(
            BuildLoginDto(captcha, user.Username, OldPassword), IpAddress, CancellationToken.None);
        var secondSession = await service.LoginAsync(
            BuildLoginDto(captcha, user.Username, OldPassword), IpAddress, CancellationToken.None);
        var originalHash = user.PasswordHash;

        var handler = new ResetPasswordCommandHandler(Db, _passwordHasher);
        var resetAt = DateTime.UtcNow;
        var result = await handler.Handle(
            new ResetPasswordCommand(user.Id, new ResetPasswordDto(NewPassword)), CancellationToken.None);
        result.Should().BeTrue();

        var storedUser = await GetStoredUserAsync(user.Id);
        storedUser.PasswordHash.Should().NotBe(originalHash);
        _passwordHasher.Verify(NewPassword, storedUser.PasswordHash).Should().BeTrue();
        _passwordHasher.Verify(OldPassword, storedUser.PasswordHash).Should().BeFalse();
        storedUser.MustChangePassword.Should().BeTrue();

        var sessions = await Db.RefreshTokens.AsNoTracking()
            .Where(t => t.UserId == user.Id)
            .ToListAsync();
        sessions.Should().HaveCount(2);
        sessions.Should().OnlyContain(t => t.RevokedAt != null);
        sessions.Select(t => t.Token).Should().BeEquivalentTo(
            new[] { firstSession.RefreshToken, secondSession.RefreshToken });
        // ExecuteUpdateAsync dùng DateTime.UtcNow thật (handler không inject IDateTimeProvider).
        sessions.Should().OnlyContain(t => t.RevokedAt >= resetAt.AddSeconds(-1));

        var loginWithNewPassword = await service.LoginAsync(
            BuildLoginDto(captcha, user.Username, NewPassword), IpAddress, CancellationToken.None);
        loginWithNewPassword.RefreshToken.Should().NotBeNullOrWhiteSpace();
    }

    // ===== Captcha =====

    [IntegrationFact]
    public void Captcha_validate_succeeds_once_and_rejects_replay()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new CaptchaService(cache);
        var challenge = service.Generate();
        var answer = SolveCaptcha(challenge);

        service.Validate(challenge.CaptchaId, answer).Should().BeTrue();
        service.Validate(challenge.CaptchaId, answer).Should().BeFalse("captcha chỉ dùng được một lần");
    }

    [IntegrationFact]
    public void Captcha_rejects_wrong_answer_and_consumes_entry()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new CaptchaService(cache);
        var challenge = service.Generate();
        var answer = SolveCaptcha(challenge);
        var wrongAnswer = (int.Parse(answer, CultureInfo.InvariantCulture) + 1).ToString(CultureInfo.InvariantCulture);

        service.Validate(challenge.CaptchaId, wrongAnswer).Should().BeFalse();
        // Sai một lần thì entry cũng bị xóa, không thể thử lại.
        service.Validate(challenge.CaptchaId, answer).Should().BeFalse();
    }

    [IntegrationFact]
    public void Captcha_rejects_expired_entry()
    {
        var systemClock = new MutableSystemClock();
        using var cache = new MemoryCache(new MemoryCacheOptions { Clock = systemClock });
        var service = new CaptchaService(cache);
        var challenge = service.Generate();
        var answer = SolveCaptcha(challenge);

        // CaptchaService đặt hạn 5 phút (TimeSpan.FromMinutes(5)).
        systemClock.UtcNow = systemClock.UtcNow.AddMinutes(5).AddSeconds(1);

        service.Validate(challenge.CaptchaId, answer).Should().BeFalse();
    }

    private sealed class MutableDateTimeProvider : IDateTimeProvider
    {
        public DateTime UtcNow { get; set; } = new(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);
        public DateTime Now => UtcNow;
    }

    private sealed class MutableSystemClock : ISystemClock
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);
    }
}
