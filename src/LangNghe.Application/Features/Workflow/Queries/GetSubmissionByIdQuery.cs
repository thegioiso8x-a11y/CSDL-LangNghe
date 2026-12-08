using LangNghe.Application.Common;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using LangNghe.Application.Features.PeriodicMetric.Dtos;
using LangNghe.Application.Features.Workflow.Dtos;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Application.Features.Workflow.Queries;

public record GetSubmissionByIdQuery(long Id) : IRequest<ApiResponse<SubmissionDto>>;

public class GetSubmissionByIdQueryHandler : IRequestHandler<GetSubmissionByIdQuery, ApiResponse<SubmissionDto>>
{
    private readonly ILangNgheDbContext _context;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUser;

    public GetSubmissionByIdQueryHandler(ILangNgheDbContext context, IMapper mapper, ICurrentUserService currentUser)
    {
        _context = context;
        _mapper = mapper;
        _currentUser = currentUser;
    }

    public async Task<ApiResponse<SubmissionDto>> Handle(GetSubmissionByIdQuery request, CancellationToken cancellationToken)
    {
        var entity = await _context.SubmissionWorkflows
            .AsNoTracking()
            .Include(x => x.CraftVillage)
                .ThenInclude(x => x!.Region)
            .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (entity == null)
            throw new NotFoundException($"Không tìm thấy hồ sơ trình duyệt với định danh ({request.Id}).");

        // Kiểm tra phân quyền theo địa bàn (DataScope) — chống IDOR, fail-closed.
        //  - Thiếu/không hợp lệ DataScope: từ chối.
        //  - TW (1): bỏ qua.
        //  - Tỉnh (2): hồ sơ phải thuộc Xã có Tỉnh mẹ = RegionId của user.
        //  - Xã (3): hồ sơ phải thuộc đúng Xã = RegionId của user.
        var dataScope = _currentUser.DataScope;
        if (dataScope is null)
            throw new BusinessException("Không xác định được phạm vi dữ liệu (DataScope) của tài khoản đang đăng nhập");
        if (dataScope is not (1 or 2 or 3))
            throw new BusinessException("Phạm vi dữ liệu (DataScope) không hợp lệ");

        if (dataScope == 2)
        {
            var provinceId = entity.CraftVillage?.Region?.ParentId;
            if (!_currentUser.RegionId.HasValue || provinceId is null || provinceId != _currentUser.RegionId)
                throw new ForbiddenException("Bạn không có quyền xem hồ sơ của vùng này.");
        }
        else if (dataScope == 3)
        {
            if (!_currentUser.RegionId.HasValue || entity.CraftVillage?.RegionId != _currentUser.RegionId)
                throw new ForbiddenException("Bạn không có quyền xem hồ sơ của vùng này.");
        }

        var dto = _mapper.Map<SubmissionDto>(entity);

        // Deserialize danh sách tài liệu đính kèm từ cột JSON
        if (!string.IsNullOrWhiteSpace(entity.Attachments))
        {
            try
            {
                var attachments = JsonSerializer.Deserialize<List<SubmissionAttachmentDto>>(entity.Attachments);
                if (attachments != null)
                {
                    dto = dto with { Attachments = attachments };
                }
            }
            catch (JsonException)
            {
                // Dữ liệu JSON hỏng -> bỏ qua, trả về danh sách rỗng
            }
        }

        // Lấy chi tiết 47 chỉ tiêu định kỳ theo làng nghề + kỳ báo cáo của hồ sơ
        var metric = await _context.VillagePeriodicMetrics
            .AsNoTracking()
            .Include(x => x.CraftVillage)
            .Include(x => x.Commune)
            .Include(x => x.Province)
            .Include(x => x.ExportCategory)
            .Include(x => x.OutputUnit)
            .Where(x => x.CraftVillageId == entity.CraftVillageId && x.ReportPeriod == entity.ReportPeriod)
            .OrderByDescending(x => x.ImportedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (metric != null)
        {
            var metricDto = new MetricDto(
                metric.Id,
                metric.CraftVillageId,
                metric.CraftVillage?.Name,
                metric.CommuneId,
                metric.Commune?.Name,
                metric.ProvinceId,
                metric.Province?.Name,
                metric.ReportPeriod,
                metric.PeriodType,
                metric.ImportBatchId,
                metric.BrandProtection,
                metric.HasOCOP3Star,
                metric.ProductionProcess,
                metric.ExportRate,
                metric.ExportCategoryId,
                metric.ExportCategory?.Name,
                metric.ImportMaterialRate,
                metric.HouseholdCount,
                metric.EnterpriseCount,
                metric.ProductionArea,
                metric.ActiveMonths,
                metric.Output,
                metric.OutputUnitId,
                metric.OutputUnit?.Name,
                metric.Revenue,
                metric.GrowthRate,
                metric.TotalLabor,
                metric.TrainedLaborRate,
                metric.ArtisanCount,
                metric.TrainingNeed,
                metric.AvgIncome,
                metric.DigitalLevel,
                metric.HasWebsite,
                metric.HasMuseum,
                metric.HasDocArchive,
                metric.HasWasteCollection,
                metric.HasWasteWaterSystem,
                metric.HasSolidWasteSystem,
                metric.HasEmissionTreatment,
                metric.HasDedicatedZone,
                metric.HasSupportPolicy,
                metric.SupportFunding,
                metric.HasTourismActivity,
                metric.HasTourLinkage,
                metric.AnnualVisitors,
                metric.ExportValueVND,
                metric.IsEffective,
                metric.ImportedAt,
                metric.DataSource
            );

            dto = dto with { PeriodicMetric = metricDto };
        }

        return ApiResponse<SubmissionDto>.Ok(dto);
    }
}
