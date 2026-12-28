using LangNghe.Application.Features.Auth.DTOs;
using LangNghe.Application.Features.Auth.Interfaces;
using LangNghe.Application.Features.Notifications.Interfaces;
using LangNghe.Application.Features.Uploads.Interfaces;
using LangNghe.Domain.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using DomainUser = LangNghe.Domain.Entities.User;

namespace LangNghe.Tests.TestSupport;

/// <summary>Hash giả lập nhanh (tránh BCrypt work factor 12 trong unit test).</summary>
public sealed class FakePasswordHasher : IPasswordHasher
{
    private const string Prefix = "H:";

    public string Hash(string password) => Prefix + password;

    public bool Verify(string password, string hash) => hash == Prefix + password;
}

/// <summary>JWT service giả lập: cấp token tất định, không ký thật.</summary>
public sealed class FakeJwtTokenService : IJwtTokenService
{
    private int _counter;

    public string GenerateAccessToken(DomainUser user, IEnumerable<string> roles, IEnumerable<string> permissions)
        => $"access-{user.Id}";

    public string GenerateRefreshToken() => $"refresh-generated-{++_counter}";

    public int? ValidateAccessToken(string token) => null;

    public (string accessToken, string refreshToken, DateTime accessExpiresAt) IssueTokenPair(
        DomainUser user, IEnumerable<string> roles, IEnumerable<string> permissions)
        => ($"access-{user.Id}-{++_counter}", $"refresh-{user.Id}-{_counter}", DateTime.UtcNow.AddHours(1));
}

/// <summary>Captcha giả lập, cho phép bật/tắt hợp lệ.</summary>
public sealed class FakeCaptchaService : ICaptchaService
{
    public bool IsValid { get; set; } = true;

    public CaptchaResponseDto Generate() => new()
    {
        CaptchaId = "captcha",
        TargetX = null,
        TrackWidth = 280,
        ThumbWidth = 40,
        Tolerance = 6,
        BackgroundSvg = "<svg />",
    };

    public bool Validate(string captchaId, string answer) => IsValid;
}

/// <summary>Ghi lại lời gọi thông báo để assert.</summary>
public sealed class RecordingNotificationService : INotificationService
{
    public List<(int UserId, string Title, string? EntityId)> Created { get; } = new();
    public List<(int[] UserIds, string Title)> CreatedBulk { get; } = new();

    public Task CreateAsync(int userId, string title, string? message, string type,
        string? entityType = null, string? entityId = null, string? linkUrl = null,
        CancellationToken ct = default)
    {
        Created.Add((userId, title, entityId));
        return Task.CompletedTask;
    }

    public Task CreateBulkAsync(IEnumerable<int> userIds, string title, string? message, string type,
        string? entityType = null, string? entityId = null, string? linkUrl = null,
        CancellationToken ct = default)
    {
        CreatedBulk.Add((userIds.ToArray(), title));
        return Task.CompletedTask;
    }

    public Task<int> CountUnreadAsync(int userId, CancellationToken ct = default) => Task.FromResult(0);
}

/// <summary>IWebHostEnvironment trỏ tới thư mục tạm để test FileStorageService mà không cần cả web host.</summary>
public sealed class FakeWebHostEnvironment : IWebHostEnvironment
{
    public FakeWebHostEnvironment(string webRootPath)
    {
        WebRootPath = webRootPath;
        Directory.CreateDirectory(webRootPath);
        WebRootFileProvider = new PhysicalFileProvider(webRootPath);
    }

    public string ApplicationName { get; set; } = "LangNghe.Tests";
    public string WebRootPath { get; set; }
    public IFileProvider WebRootFileProvider { get; set; }
    public string EnvironmentName { get; set; } = "Development";
    public string ContentRootPath { get; set; } = Directory.GetCurrentDirectory();
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}

/// <summary>IFileStorageService giả lập để test controller.</summary>
public sealed class StubFileStorageService : IFileStorageService
{
    public Task<string> SaveImageAsync(Stream stream, string originalFileName, string category, CancellationToken ct = default)
        => Task.FromResult($"/uploads/{category}/image.png");

    public Task<string> SaveDocumentAsync(Stream stream, string originalFileName, string category, CancellationToken ct = default)
        => Task.FromResult($"/uploads/{category}/doc.pdf");

    public Task DeleteAsync(string relativeUrl, CancellationToken ct = default) => Task.CompletedTask;
}
