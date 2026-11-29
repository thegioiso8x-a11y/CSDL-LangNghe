using Microsoft.AspNetCore.Http;

namespace LangNghe.API.Controllers;

/// <summary>
/// Request upload tài liệu đính kèm (PDF/DOC/DOCX/XLS/XLSX).
/// </summary>
public class UploadDocumentRequest
{
    public IFormFile File { get; set; } = null!;
    public string Category { get; set; } = "submissions";
}
