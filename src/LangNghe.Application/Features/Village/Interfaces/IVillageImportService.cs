using LangNghe.Application.Features.Village.Dtos;

namespace LangNghe.Application.Features.Village.Interfaces;

/// <summary>Đọc, validate và import danh sách Làng nghề từ file Excel dslangnghe.xlsx.</summary>
public interface IVillageImportService
{
    /// <summary>Xem trước kết quả validate, KHÔNG ghi DB.</summary>
    Task<VillageImportPreviewDto> PreviewAsync(Stream stream, string importMode, CancellationToken cancellationToken);

    /// <summary>Thực thi import theo chế độ UPSERT/INSERT_ONLY/UPDATE_ONLY; rollback nếu lỗi &gt; 10%.</summary>
    Task<VillageImportResultDto> ImportAsync(Stream stream, string fileName, long fileSizeBytes, string importMode, CancellationToken cancellationToken);

    /// <summary>Tải file Excel mẫu theo cấu trúc dslangnghe.xlsx (sheet Tong_LangNghe_Nghe + sheet tra cứu xã).</summary>
    Task<byte[]> CreateTemplateAsync(CancellationToken cancellationToken);
}
