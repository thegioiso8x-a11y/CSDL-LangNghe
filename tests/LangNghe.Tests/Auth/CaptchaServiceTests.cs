using System.Globalization;
using FluentAssertions;
using LangNghe.Infrastructure.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Internal;

namespace LangNghe.Tests.Auth;

public class CaptchaServiceTests
{
    private const string CachePrefix = "captcha:";

    private static int ReadTarget(IMemoryCache cache, string captchaId)
    {
        var found = cache.TryGetValue($"{CachePrefix}{captchaId}", out int targetX);
        found.Should().BeTrue("captcha vừa sinh phải được lưu trong cache");
        return targetX;
    }

    [Fact]
    public void Generate_returns_challenge_without_exposing_targetX()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new CaptchaService(cache);

        var challenge = service.Generate();

        Guid.TryParseExact(challenge.CaptchaId, "N", out _).Should().BeTrue();
        challenge.TargetX.Should().BeNull();
        challenge.TrackWidth.Should().Be(CaptchaService.TrackWidth);
        challenge.ThumbWidth.Should().Be(CaptchaService.ThumbWidth);
        challenge.Tolerance.Should().Be(CaptchaService.Tolerance);
        challenge.BackgroundSvg.Should().Contain("<svg");

        var targetX = ReadTarget(cache, challenge.CaptchaId);
        targetX.Should().BeInRange(CaptchaService.MinTargetX, CaptchaService.MaxTargetX);
        challenge.BackgroundSvg.Should().Contain($"x=\"{targetX}\"");
    }

    [Fact]
    public void Generate_creates_unique_ids_and_targets_within_allowed_range()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new CaptchaService(cache);
        var ids = new HashSet<string>();
        var targets = new HashSet<int>();

        for (var i = 0; i < 50; i++)
        {
            var challenge = service.Generate();
            ids.Add(challenge.CaptchaId).Should().BeTrue();
            targets.Add(ReadTarget(cache, challenge.CaptchaId));
        }

        targets.Should().OnlyContain(x => x >= CaptchaService.MinTargetX && x <= CaptchaService.MaxTargetX);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(6, true)]
    [InlineData(-6, true)]
    [InlineData(7, false)]
    [InlineData(-7, false)]
    public void Validate_applies_tolerance_and_consumes_captcha(int delta, bool expected)
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new CaptchaService(cache);
        var challenge = service.Generate();
        var targetX = ReadTarget(cache, challenge.CaptchaId);
        var answer = (targetX + delta).ToString(CultureInfo.InvariantCulture);

        service.Validate(challenge.CaptchaId, answer).Should().Be(expected);
        service.Validate(challenge.CaptchaId, targetX.ToString(CultureInfo.InvariantCulture))
            .Should().BeFalse("captcha chỉ được sử dụng một lần");
    }

    [Fact]
    public void Validate_rejects_invalid_answer_and_consumes_entry()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new CaptchaService(cache);
        var challenge = service.Generate();
        var targetX = ReadTarget(cache, challenge.CaptchaId);

        service.Validate(challenge.CaptchaId, "khong-phai-so").Should().BeFalse();
        service.Validate(challenge.CaptchaId, targetX.ToString(CultureInfo.InvariantCulture)).Should().BeFalse();
    }

    [Fact]
    public void Validate_rejects_missing_or_unknown_captcha()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new CaptchaService(cache);

        service.Validate(string.Empty, "100").Should().BeFalse();
        service.Validate("khong-ton-tai", "100").Should().BeFalse();
    }

    [Fact]
    public void Validate_rejects_expired_captcha()
    {
        var systemClock = new MutableSystemClock();
        using var cache = new MemoryCache(new MemoryCacheOptions { Clock = systemClock });
        var service = new CaptchaService(cache);
        var challenge = service.Generate();
        var targetX = ReadTarget(cache, challenge.CaptchaId);

        systemClock.UtcNow = systemClock.UtcNow.AddMinutes(5).AddSeconds(1);

        service.Validate(challenge.CaptchaId, targetX.ToString(CultureInfo.InvariantCulture)).Should().BeFalse();
    }

    private sealed class MutableSystemClock : ISystemClock
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);
    }
}
