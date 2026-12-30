using LangNghe.Application.Common;
using LangNghe.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using LangNghe.Application.Features.Village.Dtos;

namespace LangNghe.Application.Features.Village.Queries;

public record GetVillageListQuery(VillageFilterDto Dto) : IRequest<PagedResult<VillageListDto>>;

public class GetVillageListQueryHandler : IRequestHandler<GetVillageListQuery, PagedResult<VillageListDto>>
{
    private readonly ILangNgheDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public GetVillageListQueryHandler(ILangNgheDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<PagedResult<VillageListDto>> Handle(GetVillageListQuery request, CancellationToken cancellationToken)
    {
        var filter = request.Dto;
        var query = _context.CraftVillages.AsNoTracking().AsQueryable()
            .ApplyDataScopeFilter(_currentUserService)
            .ApplyVillageFilters(filter);

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(v => v.UpdatedAt.HasValue ? v.UpdatedAt : v.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(v => new VillageListDto(
                v.Id,
                v.VillageCode,
                v.Name,
                v.ImageUrl,
                v.Latitude,
                v.Longitude,
                v.Region != null && v.Region.Parent != null ? v.Region.Parent.Name : null,
                v.Region != null ? v.Region.Name : null,
                v.VillageType != null ? v.VillageType.Name : null,
                v.Classification != null ? v.Classification.Name : null,
                v.Status,
                v.IsPublished,
                v.RecognitionDate,
                v.UpdatedAt,
                v.IdentifierCode
            ))
            .ToListAsync(cancellationToken);

        return new PagedResult<VillageListDto>(items, filter.Page, filter.PageSize, totalItems);
    }
}
