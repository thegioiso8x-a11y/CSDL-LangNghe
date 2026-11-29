using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Application.Features.Village.Commands;

public record PublishVillageCommand(int Id, bool Publish) : IRequest<bool>;

public class PublishVillageCommandHandler : IRequestHandler<PublishVillageCommand, bool>
{
    private readonly ILangNgheDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IVillageOwnershipService _villageOwnership;

    public PublishVillageCommandHandler(
        ILangNgheDbContext context,
        ICurrentUserService currentUserService,
        IVillageOwnershipService villageOwnership)
    {
        _context = context;
        _currentUserService = currentUserService;
        _villageOwnership = villageOwnership;
    }

    public async Task<bool> Handle(PublishVillageCommand request, CancellationToken cancellationToken)
    {
        var entity = await _context.CraftVillages.AsTracking()
            .FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken);

        if (entity == null)
        {
            throw new NotFoundException("CraftVillage", request.Id);
        }

        // Cho phép TW (1) và Tỉnh (2) thực hiện công bố.
        var dataScope = _currentUserService.DataScope;
        if (dataScope != 1 && dataScope != 2)
            throw new ForbiddenException("Chỉ cấp TW hoặc Tỉnh mới có quyền công bố.");

        // Tỉnh (DataScope=2) chỉ được công bố làng nghề thuộc tỉnh mình.
        if (dataScope == 2)
        {
            await _villageOwnership.ValidateVillageAccessAsync(request.Id, cancellationToken);
        }

        if (request.Publish)
        {
            entity.IsPublished = true;
            entity.PublishedAt = DateTime.UtcNow;
            entity.Status = 1;
        }
        else
        {
            entity.IsPublished = false;
            entity.PublishedAt = null;
            entity.Status = 0;
        }

        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedBy = _currentUserService.UserId;

        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
