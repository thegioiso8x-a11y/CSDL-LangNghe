namespace LangNghe.Application.Features.Village.Dtos;

/// <summary>Một dòng làng nghề sau khi đọc và validate file dslangnghe.xlsx.</summary>
public record VillageImportRowDto(
    int RowNumber,
    string? VillageCode,
    string? Name,
    int? RegionId,
    string? RegionCode,
    int? ClassificationId,
    int? VillageTypeId,
    int? IndustryGroupId,
    string? RecognitionDate,
    string? RecognitionDecision,
    string? Address,
    bool NeedRestoration,
    byte Status,
    bool IsValid,
    List<string> Errors);

/// <summary>Kết quả phân tích file import làng nghề (chưa ghi DB).</summary>
public record VillageImportPreviewDto(
    int TotalRows,
    int ValidRows,
    int ErrorRows,
    List<VillageImportRowDto> Rows);

/// <summary>Một lỗi của dòng import làng nghề.</summary>
public record VillageImportErrorDto(int RowNumber, string? VillageCode, string Message);

/// <summary>Kết quả import làng nghề vào cơ sở dữ liệu.</summary>
public record VillageImportResultDto(
    int TotalRows,
    int ImportedRows,
    int UpdatedRows,
    int ErrorRows,
    List<VillageImportErrorDto> Errors);
