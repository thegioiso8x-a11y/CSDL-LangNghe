using LangNghe.Application.Common;
using LangNghe.Application.Features.Village.Dtos;
using LangNghe.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Application.Features.Village.Queries;

/// <summary>
/// Truy vấn danh sách làng nghề đã có tọa độ phục vụ hiển thị bản đồ.
/// </summary>
public record GetVillageGeoListQuery(VillageFilterDto Dto) : IRequest<ApiResponse<VillageGeoListDto>>;

/// <summary>
/// Xử lý truy vấn danh sách tọa độ làng nghề.
/// </summary>
public class GetVillageGeoListQueryHandler
    : IRequestHandler<GetVillageGeoListQuery, ApiResponse<VillageGeoListDto>>
{
    private readonly ILangNgheDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public GetVillageGeoListQueryHandler(ILangNgheDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    /// <summary>
    /// Lấy danh sách làng nghề đã có tọa độ theo điều kiện lọc.
    /// TotalCount tính sau khi lọc + DataScope (gồm cả làng nghề chưa có tọa độ).
    /// </summary>
    public async Task<ApiResponse<VillageGeoListDto>> Handle(
        GetVillageGeoListQuery request,
        CancellationToken cancellationToken)
    {
        var filter = request.Dto;
        var query = _context.CraftVillages
            .AsNoTracking()
            .ApplyDataScopeFilter(_currentUserService)
            .ApplyVillageFilters(filter);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Where(v => v.Latitude != null && v.Longitude != null)
            .OrderBy(v => v.Name)
            .Select(v => new VillageGeoDto(
                v.Id,
                v.VillageCode,
                v.Name,
                v.ImageUrl,
                v.Latitude.GetValueOrDefault(),
                v.Longitude.GetValueOrDefault(),
                v.Region != null && v.Region.Parent != null ? v.Region.Parent.Name : null,
                v.Region != null ? v.Region.Name : null,
                v.Region != null ? v.Region.ParentId : null,
                v.RegionId,
                v.VillageType != null ? v.VillageType.Name : null,
                v.Classification != null ? v.Classification.Name : null,
                v.IsPublished,
                v.IdentifierCode))
            .ToListAsync(cancellationToken);

        return ApiResponse<VillageGeoListDto>.Ok(new VillageGeoListDto(totalCount, items));
    }
}
