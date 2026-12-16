using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using LangNghe.Application.Common;
using LangNghe.Application.Features.Region.Commands;
using LangNghe.Application.Features.Region.Dtos;
using LangNghe.Application.Features.Region.Interfaces;
using LangNghe.Application.Features.Region.Queries;
using LangNghe.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LangNghe.API.Controllers;

[ApiController]
[Route("api/v1/regions")]
[Authorize]
public class RegionsController : ControllerBase
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IMediator _mediator;
    private readonly IRegionImportService _regionImportService;

    public RegionsController(IMediator mediator, IRegionImportService regionImportService)
    {
        _mediator = mediator;
        _regionImportService = regionImportService;
    }

    [HttpGet]
    public async Task<IActionResult> GetList([FromQuery] RegionFilterDto filter, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetRegionListQuery(filter), cancellationToken);
        return Ok(ApiResponse<PagedResult<RegionDto>>.Ok(result));
    }

    [HttpGet("tree")]
    public async Task<IActionResult> GetTree(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetRegionTreeQuery(), cancellationToken);
        return Ok(ApiResponse<List<RegionTreeDto>>.Ok(result));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetRegionByIdQuery(id), cancellationToken);
        return Ok(ApiResponse<RegionDto>.Ok(result));
    }

    [HttpPost]
    [Authorize(Policy = "DimManage")]
    public async Task<IActionResult> Create([FromBody] CreateRegionDto dto, CancellationToken cancellationToken)
    {
        var id = await _mediator.Send(new CreateRegionCommand(dto), cancellationToken);
        return Ok(ApiResponse<int>.Ok(id, "Tạo thành công"));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "DimManage")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateRegionDto dto, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateRegionCommand(id, dto), cancellationToken);
        return Ok(ApiResponse<bool>.Ok(true, "Cập nhật thành công"));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "DimManage")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteRegionCommand(id), cancellationToken);
        return Ok(ApiResponse<bool>.Ok(true, "Xóa thành công"));
    }

    /// <summary>Tải file Excel mẫu import địa bàn (sheet DS Xa_2026) kèm 2 dòng mẫu thật.</summary>
    [HttpGet("import/template")]
    [Authorize(Policy = "ConfigManage")]
    public async Task<IActionResult> DownloadImportTemplate(CancellationToken cancellationToken)
        => File(await _regionImportService.CreateTemplateAsync(cancellationToken), ExcelContentType, "dsxa-2026-template.xlsx");

    /// <summary>Xem trước kết quả validate file địa bàn, KHÔNG ghi dữ liệu.</summary>
    [HttpPost("import/preview")]
    [Authorize(Policy = "ConfigManage")]
    public async Task<ActionResult<ApiResponse<RegionImportPreviewDto>>> PreviewImport([FromForm] RegionImportRequest request, CancellationToken cancellationToken)
    {
        var file = request.File;
        var importMode = request.ImportMode;

        ValidateImportFile(file);
        using var stream = file.OpenReadStream();
        return Ok(ApiResponse<RegionImportPreviewDto>.Ok(await _regionImportService.PreviewAsync(stream, importMode, cancellationToken)));
    }

    /// <summary>Import chính thức danh sách địa bàn hành chính từ file Excel (2 pha Tỉnh → Xã).</summary>
    [HttpPost("import")]
    [Authorize(Policy = "ConfigManage")]
    public async Task<ActionResult<ApiResponse<RegionImportResultDto>>> Import([FromForm] RegionImportRequest request, CancellationToken cancellationToken)
    {
        var file = request.File;
        var importMode = request.ImportMode;

        ValidateImportFile(file);
        using var stream = file.OpenReadStream();
        var result = await _regionImportService.ImportAsync(stream, file.FileName, file.Length, importMode, cancellationToken);
        return Ok(ApiResponse<RegionImportResultDto>.Ok(result, "Import địa bàn hành chính thành công"));
    }

    private static void ValidateImportFile(IFormFile file)
    {
        if (file == null || file.Length == 0) throw new BusinessException("File không được trống");
        if (file.Length > 20 * 1024 * 1024) throw new BusinessException("Kích thước file không được vượt quá 20MB");
        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase)) throw new BusinessException("Chỉ hỗ trợ file Excel .xlsx");
    }
}

public class RegionImportRequest
{
    public IFormFile File { get; set; } = null!;
    public string ImportMode { get; set; } = "UPSERT";
}
