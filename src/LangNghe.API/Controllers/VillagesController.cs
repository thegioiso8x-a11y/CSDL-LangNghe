using LangNghe.Application.Common;
using LangNghe.Application.Features.Geocoding.Queries;
using LangNghe.Application.Features.Village.Commands;
using LangNghe.Application.Features.Village.Dtos;
using LangNghe.Application.Features.Village.Interfaces;
using LangNghe.Application.Features.Village.Queries;
using LangNghe.Domain.Constants;
using LangNghe.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.IO;

namespace LangNghe.API.Controllers;

[ApiController]
[Route("api/v1/villages")]
[Authorize]
public class VillagesController : ControllerBase
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IMediator _mediator;
    private readonly IVillageExportService _villageExportService;
    private readonly IVillageImportService _villageImportService;

    public VillagesController(IMediator mediator, IVillageExportService villageExportService, IVillageImportService villageImportService)
    {
        _mediator = mediator;
        _villageExportService = villageExportService;
        _villageImportService = villageImportService;
    }

    [HttpGet]
    [Authorize(Policy = "VillageRead")]
    public async Task<IActionResult> GetList([FromQuery] VillageFilterDto filter, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetVillageListQuery(filter), ct);
        return Ok(ApiResponse<PagedResult<VillageListDto>>.Ok(result));
    }

    /// <summary>
    /// Thống kê tổng quan làng nghề (dùng cho các thẻ KPI trên trang quản lý).
    /// Nhận cùng bộ tham số lọc như API lấy danh sách.
    /// </summary>
    [HttpGet("stats")]
    [Authorize(Policy = "VillageRead")]
    public async Task<IActionResult> GetStats([FromQuery] VillageFilterDto filter, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetVillageStatsQuery(filter), ct);
        return Ok(result);
    }

    /// <summary>
    /// Xuất báo cáo tổng hợp làng nghề theo 34 Tỉnh/Thành phố (Sheet 1: tinhthanh).
    /// Áp dụng DataScope + bộ lọc hiện tại. Dữ liệu chỉ từ bảng CraftVillage.
    /// </summary>
    [HttpGet("export/summary-province")]
    [Authorize(Policy = "VillageRead")]
    public async Task<IActionResult> ExportSummaryProvince([FromQuery] VillageFilterDto filter, CancellationToken ct)
    {
        var fileData = await _villageExportService.ExportSummaryByProvinceAsync(filter, ct);
        return File(fileData, ExcelContentType, $"bao-cao-tong-hop-tinh-{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }

    /// <summary>
    /// Xuất báo cáo chi tiết danh sách làng nghề (Sheet 2: TH-LN-LNTT).
    /// Áp dụng DataScope + bộ lọc hiện tại. Dữ liệu chỉ từ bảng CraftVillage.
    /// </summary>
    [HttpGet("export/detailed")]
    [Authorize(Policy = "VillageRead")]
    public async Task<IActionResult> ExportDetailed([FromQuery] VillageFilterDto filter, CancellationToken ct)
    {
        var fileData = await _villageExportService.ExportDetailedAsync(filter, ct);
        return File(fileData, ExcelContentType, $"bao-cao-chi-tiet-lang-nghe-{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }

    /// <summary>
    /// Xuất báo cáo tổng hợp nghề truyền thống theo Nhóm ngành nghề (Sheet 3: TH-NgheTT).
    /// Chỉ đếm làng nghề có VillageType.IsTraditional == true. Dữ liệu chỉ từ bảng CraftVillage.
    /// </summary>
    [HttpGet("export/summary-traditional")]
    [Authorize(Policy = "VillageRead")]
    public async Task<IActionResult> ExportSummaryTraditional([FromQuery] VillageFilterDto filter, CancellationToken ct)
    {
        var fileData = await _villageExportService.ExportSummaryTraditionalAsync(filter, ct);
        return File(fileData, ExcelContentType, $"bao-cao-tong-hop-nghe-truyen-thong-{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "VillageRead")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetVillageByIdQuery(id), ct);
        return Ok(ApiResponse<VillageDetailDto>.Ok(result));
    }

    [HttpGet("by-code/{code}")]
    [Authorize(Policy = "VillageRead")]
    public async Task<IActionResult> GetByCode(string code, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetVillageByCodeQuery(code), ct);
        return Ok(ApiResponse<VillageDetailDto>.Ok(result));
    }

    [HttpGet("geo")]
    [Authorize(Policy = "VillageRead")]
    public async Task<IActionResult> GetGeoList([FromQuery] VillageFilterDto filter, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetVillageGeoListQuery(filter), ct);
        return Ok(result);
    }

    /// <summary>
    /// Geocode địa chỉ khi tạo mới làng nghề, trước khi có ID.
    /// </summary>
    [HttpPost("geocode-address")]
    [Authorize(Policy = "VillageRead")]
    public async Task<IActionResult> GeocodeAddress(
        [FromBody] GeocodeAddressRequest request,
        CancellationToken ct)
    {
        var result = await _mediator.Send(new GeocodeAddressQuery(request.Address), ct);
        return Ok(result);
    }

    /// <summary>Tải file Excel mẫu import làng nghề (dslangnghe.xlsx) theo phạm vi user hiện tại.</summary>
    [HttpGet("import/template")]
    [Authorize(Policy = "VillageCreate")]
    public async Task<IActionResult> DownloadImportTemplate(CancellationToken ct)
        => File(await _villageImportService.CreateTemplateAsync(ct), ExcelContentType, "dslangnghe-template.xlsx");

    /// <summary>Xem trước kết quả validate file làng nghề, KHÔNG ghi dữ liệu.</summary>
    [HttpPost("import/preview")]
    [Authorize(Policy = "VillageCreate")]
    public async Task<ActionResult<ApiResponse<VillageImportPreviewDto>>> PreviewImport([FromForm] VillageImportRequest request, CancellationToken ct)
    {
        var file = request.File;
        var importMode = request.ImportMode;

        ValidateImportFile(file);
        using var stream = file.OpenReadStream();
        return Ok(ApiResponse<VillageImportPreviewDto>.Ok(await _villageImportService.PreviewAsync(stream, importMode, ct)));
    }

    /// <summary>Import chính thức danh sách làng nghề từ file Excel.</summary>
    [HttpPost("import")]
    [Authorize(Policy = "VillageCreate")]
    public async Task<ActionResult<ApiResponse<VillageImportResultDto>>> Import([FromForm] VillageImportRequest request, CancellationToken ct)
    {
        var file = request.File;
        var importMode = request.ImportMode;

        ValidateImportFile(file);
        using var stream = file.OpenReadStream();
        var result = await _villageImportService.ImportAsync(stream, file.FileName, file.Length, importMode, ct);
        return Ok(ApiResponse<VillageImportResultDto>.Ok(result, "Import làng nghề thành công"));
    }

    [HttpPost]
    [Authorize(Policy = "VillageCreate")]
    public async Task<IActionResult> Create([FromBody] CreateVillageDto dto, CancellationToken ct)
    {
        var result = await _mediator.Send(new CreateVillageCommand(dto), ct);
        return Ok(ApiResponse<int>.Ok(result, "Tạo mới làng nghề thành công"));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "VillageUpdate")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateVillageDto dto, CancellationToken ct)
    {
        var result = await _mediator.Send(new UpdateVillageCommand(id, dto), ct);
        return Ok(ApiResponse<bool>.Ok(result, "Cập nhật làng nghề thành công"));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "VillageDelete")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await _mediator.Send(new DeleteVillageCommand(id), ct);
        return Ok(ApiResponse<bool>.Ok(result, "Xóa làng nghề thành công"));
    }

    [HttpPost("{id:int}/publish")]
    [Authorize(Policy = "VillagePublish")]
    public async Task<IActionResult> Publish(int id, [FromQuery] bool publish, CancellationToken ct)
    {
        var result = await _mediator.Send(new PublishVillageCommand(id, publish), ct);
        var message = publish ? "Công bố làng nghề thành công" : "Hủy công bố làng nghề thành công";
        return Ok(ApiResponse<bool>.Ok(result, message));
    }

    /// <summary>
    /// Geocode làng nghề từ địa chỉ (dùng Nominatim).
    /// </summary>
    [HttpPost("{id:int}/geocode")]
    [Authorize(Policy = "VillageUpdate")]
    public async Task<IActionResult> Geocode(int id, CancellationToken ct)
    {
        var result = await _mediator.Send(new GeocodeVillageCommand(id), ct);
        return Ok(result);
    }

    private static void ValidateImportFile(IFormFile file)
    {
        if (file == null || file.Length == 0) throw new BusinessException("File không được trống");
        if (file.Length > 20 * 1024 * 1024) throw new BusinessException("Kích thước file không được vượt quá 20MB");
        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase)) throw new BusinessException("Chỉ hỗ trợ file Excel .xlsx");
    }
}

public record GeocodeAddressRequest(string Address);

public class VillageImportRequest
{
    public IFormFile File { get; set; } = null!;
    public string ImportMode { get; set; } = "UPSERT";
}

