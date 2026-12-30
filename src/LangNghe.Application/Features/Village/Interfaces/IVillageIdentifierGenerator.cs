using System.Threading;
using System.Threading.Tasks;

namespace LangNghe.Application.Features.Village.Interfaces;

/// <summary>
/// Sinh mã định danh cho làng nghề theo format {MaTinh:D2}-{MaXa:D5}-{IndustryGroupId}-{STT:D3}.
/// </summary>
public interface IVillageIdentifierGenerator
{
    /// <summary>
    /// Sinh mã định danh tiếp theo cho tổ hợp (xã, nhóm ngành).
    /// Trả null nếu thiếu địa bàn/nhóm ngành hoặc RegionCode không hợp lệ (không throw).
    /// </summary>
    Task<string?> GenerateAsync(int? regionId, int? industryGroupId, int? excludeVillageId, CancellationToken cancellationToken = default);
}
