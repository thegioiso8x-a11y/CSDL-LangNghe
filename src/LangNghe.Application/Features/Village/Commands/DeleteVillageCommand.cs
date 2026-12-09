using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Application.Features.Village.Commands;

public record DeleteVillageCommand(int Id) : IRequest<bool>;

public class DeleteVillageCommandHandler : IRequestHandler<DeleteVillageCommand, bool>
{
    private readonly ILangNgheDbContext _context;
    private readonly IVillageOwnershipService _ownershipService;

    public DeleteVillageCommandHandler(ILangNgheDbContext context, IVillageOwnershipService ownershipService)
    {
        _context = context;
        _ownershipService = ownershipService;
    }

    public async Task<bool> Handle(DeleteVillageCommand request, CancellationToken cancellationToken)
    {
        var entity = await _context.CraftVillages.AsTracking()
            .FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken);

        if (entity == null)
        {
            throw new NotFoundException("CraftVillage", request.Id);
        }

        await _ownershipService.ValidateVillageAccessAsync(entity.Id, cancellationToken);

        var workflowsCount = await _context.SubmissionWorkflows
            .CountAsync(w => w.CraftVillageId == request.Id, cancellationToken);
        var draftsCount = await _context.VillageDrafts
            .CountAsync(d => d.CraftVillageId == request.Id, cancellationToken);

        if (workflowsCount > 0 || draftsCount > 0)
        {
            throw new BusinessException(
                $"Không thể xóa làng nghề: đang có {workflowsCount} hồ sơ trình duyệt và {draftsCount} bản nháp liên quan. Vui lòng xử lý hoặc xóa các hồ sơ này trước.");
        }

        var productsCount = await _context.Products.CountAsync(p => p.CraftVillageId == request.Id, cancellationToken);
        var artisansCount = await _context.Artisans.CountAsync(a => a.CraftVillageId == request.Id, cancellationToken);
        var metricsCount = await _context.VillagePeriodicMetrics.CountAsync(m => m.CraftVillageId == request.Id, cancellationToken);

        var totalRelations = productsCount + artisansCount + metricsCount;
        if (totalRelations > 0)
        {
            throw new BusinessException($"Không thể xóa: có {totalRelations} dữ liệu liên quan");
        }

        _context.CraftVillages.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
