using LangNghe.Application.Features.Region.Dtos;

namespace LangNghe.Application.Features.Region.Interfaces;

/// <summary>Đọc, validate và import danh sách địa bàn hành chính (Tỉnh/Xã) từ Excel.</summary>
public interface IRegionImportService
{
    /// <summary>Xem trước kết quả validate, KHÔNG ghi DB.</summary>
    Task<RegionImportPreviewDto> PreviewAsync(Stream stream, string importMode, CancellationToken cancellationToken);

    /// <summary>Đồng bộ 2 pha Tỉnh → Xã vào Dim_Regions; rollback nếu lỗi &gt; 10%.</summary>
    Task<RegionImportResultDto> ImportAsync(Stream stream, string fileName, long fileSizeBytes, string importMode, CancellationToken cancellationToken);

    /// <summary>Sinh file Excel mẫu (sheet DS Xa_2026) kèm 2 dòng mẫu thật từ Dim_Regions.</summary>
    Task<byte[]> CreateTemplateAsync(CancellationToken cancellationToken);
}
