using LangNghe.Application.Common;
using LangNghe.Application.Features.Geocoding.Queries;
using LangNghe.Application.Features.Village.Commands;
using LangNghe.Application.Features.Village.Dtos;
using LangNghe.Application.Features.Village.Interfaces;
using LangNghe.Application.Features.Village.Queries;
using LangNghe.Domain.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LangNghe.API.Controllers;

[ApiController]
[Route("api/v1/villages")]
[Authorize]
public class VillagesController : ControllerBase
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IMediator _mediator;
    private readonly IVillageExportService _villageExportService;

    public VillagesController(IMediator mediator, IVillageExportService villageExportService)
    {
        _mediator = mediator;
        _villageExportService = villageExportService;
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
    public async Task<IActionResult> GetGeoList(CancellationToken ct)
    {
        var result = await _mediator.Send(new GetVillageGeoListQuery(), ct);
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
}

public record GeocodeAddressRequest(string Address);

