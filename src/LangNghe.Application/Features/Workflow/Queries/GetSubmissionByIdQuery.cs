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

    public GetSubmissionByIdQueryHandler(ILangNgheDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<ApiResponse<SubmissionDto>> Handle(GetSubmissionByIdQuery request, CancellationToken cancellationToken)
    {
        var entity = await _context.SubmissionWorkflows
            .AsNoTracking()
            .Include(x => x.CraftVillage)
            .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (entity == null)
            throw new NotFoundException("SubmissionWorkflow không tồn tại", request.Id);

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
