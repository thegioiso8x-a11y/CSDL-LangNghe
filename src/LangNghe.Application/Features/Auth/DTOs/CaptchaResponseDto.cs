namespace LangNghe.Application.Features.Auth.DTOs;

public record CaptchaResponseDto
{
    public string CaptchaId { get; init; } = null!;

    /// <summary>Luôn null: tọa độ đích chỉ được lưu phía server, không trả về client.</summary>
    public int? TargetX { get; init; }

    public int TrackWidth { get; init; } = 280;
    public int ThumbWidth { get; init; } = 40;
    public int Tolerance { get; init; } = 6;

    /// <summary>SVG nền có sẵn ô khuyết để người dùng kéo mảnh ghép khớp vào.</summary>
    public string BackgroundSvg { get; init; } = null!;
}
