namespace LangNghe.Application.Features.Region.Dtos;

/// <summary>Một dòng xã/phường sau khi đọc và validate file DS Xa_2026.</summary>
public record RegionImportRowDto(
    int RowNumber,
    string MaTinh,
    string TenTinh,
    string MaXa,
    string TenXa,
    bool IsValid,
    List<string> Errors);

/// <summary>Kết quả phân tích file import địa bàn (chưa ghi DB).</summary>
public record RegionImportPreviewDto(
    int TotalRows,
    int ValidRows,
    int ErrorRows,
    List<RegionImportRowDto> Rows);

/// <summary>Một lỗi của dòng import địa bàn.</summary>
public record RegionImportErrorDto(int RowNumber, string? RegionCode, string Message);

/// <summary>Kết quả import địa bàn vào Dim_Regions.</summary>
public record RegionImportResultDto(
    int TotalRows,
    int InsertedRows,
    int UpdatedRows,
    int ErrorRows,
    List<RegionImportErrorDto> Errors);
