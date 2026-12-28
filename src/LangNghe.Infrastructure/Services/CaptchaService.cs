using System.Globalization;
using LangNghe.Application.Features.Auth.DTOs;
using LangNghe.Application.Features.Auth.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace LangNghe.Infrastructure.Services;

public class CaptchaService : ICaptchaService
{
    public const int TrackWidth = 280;
    public const int ThumbWidth = 40;
    public const int MinTargetX = 40;
    public const int MaxTargetX = 240;
    public const int Tolerance = 6;

    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);

    private readonly IMemoryCache _cache;

    public CaptchaService(IMemoryCache cache)
    {
        _cache = cache;
    }

    public CaptchaResponseDto Generate()
    {
        var captchaId = Guid.NewGuid().ToString("N");
        var targetX = Random.Shared.Next(MinTargetX, MaxTargetX + 1);

        _cache.Set($"captcha:{captchaId}", targetX, Ttl);

        return new CaptchaResponseDto
        {
            CaptchaId = captchaId,
            TargetX = null,
            TrackWidth = TrackWidth,
            ThumbWidth = ThumbWidth,
            Tolerance = Tolerance,
            BackgroundSvg = BuildBackgroundSvg(targetX)
        };
    }

    public bool Validate(string captchaId, string answer)
    {
        if (string.IsNullOrWhiteSpace(captchaId))
        {
            return false;
        }

        var cacheKey = $"captcha:{captchaId}";
        if (!_cache.TryGetValue(cacheKey, out int targetX))
        {
            return false;
        }

        // Luôn xóa ngay sau khi đọc để chống replay, kể cả khi đáp án sai.
        _cache.Remove(cacheKey);

        return int.TryParse(answer, NumberStyles.Integer, CultureInfo.InvariantCulture, out int offsetX)
            && Math.Abs(offsetX - targetX) <= Tolerance;
    }

    private static string BuildBackgroundSvg(int targetX)
    {
        var slotHeight = 36;
        var slotY = (48 - slotHeight) / 2;
        var thumbHeight = slotHeight;

        return $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="{TrackWidth}" height="48" viewBox="0 0 {TrackWidth} 48">
              <defs>
                <linearGradient id="bg" x1="0" y1="0" x2="1" y2="1">
                  <stop offset="0%" stop-color="#e6f4ff"/>
                  <stop offset="55%" stop-color="#bae0ff"/>
                  <stop offset="100%" stop-color="#91caff"/>
                </linearGradient>
              </defs>
              <rect width="{TrackWidth}" height="48" rx="10" fill="url(#bg)"/>
              <path d="M0 34 Q70 20 140 31 T280 25 V48 H0 Z" fill="#ffffff" fill-opacity="0.3"/>
              <circle cx="42" cy="12" r="8" fill="#ffffff" fill-opacity="0.25"/>
              <circle cx="238" cy="38" r="11" fill="#001529" fill-opacity="0.08"/>
              <rect x="{targetX}" y="{slotY}" width="{ThumbWidth}" height="{thumbHeight}" rx="8"
                    fill="#001529" fill-opacity="0.24" stroke="#ffffff" stroke-width="2" stroke-dasharray="4 3"/>
            </svg>
            """;
    }
}
