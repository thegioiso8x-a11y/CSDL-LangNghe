using System.Threading;
using System.Threading.Tasks;
using LangNghe.Application.Features.Village.Dtos;

namespace LangNghe.Application.Features.Village.Interfaces;

/// <summary>
/// Dịch vụ xuất báo cáo Excel cho module Làng nghề.
/// Toàn bộ dữ liệu lấy từ bảng CraftVillage (Dim_CraftVillages) — KHÔNG dùng bảng PeriodicMetric.
/// </summary>
public interface IVillageExportService
{
    /// <summary>
    /// Báo cáo tổng hợp theo 34 Tỉnh/Thành phố (Sheet 1: tinhthanh).
    /// Cột: STT | TÊN ĐỊA PHƯƠNG | Tổng số LN, LNTT | Làng nghề | Làng nghề TT.
    /// </summary>
    Task<byte[]> ExportSummaryByProvinceAsync(VillageFilterDto filter, CancellationToken ct);

    /// <summary>
    /// Báo cáo chi tiết danh sách làng nghề (Sheet 2: TH-LN-LNTT).
    /// Cột: STT | Mã LN | Tỉnh/TP | Tên làng nghề | Địa chỉ (Xã/Phường) | Mã Xã/Phường | Loại hình (LN/LNTT) | Nhóm ngành nghề | Năm công nhận.
    /// Các cột mã được định dạng Text để giữ số 0 ở đầu.
    /// </summary>
    Task<byte[]> ExportDetailedAsync(VillageFilterDto filter, CancellationToken ct);

    /// <summary>
    /// Báo cáo tổng hợp nghề truyền thống (Sheet 3: TH-NgheTT).
    /// Chỉ đếm các làng nghề có VillageType.IsTraditional == true, group theo Nhóm ngành nghề.
    /// Cột: STT | Tên địa phương/Nhóm ngành | Số lượng Nghề TT.
    /// </summary>
    Task<byte[]> ExportSummaryTraditionalAsync(VillageFilterDto filter, CancellationToken ct);
}
