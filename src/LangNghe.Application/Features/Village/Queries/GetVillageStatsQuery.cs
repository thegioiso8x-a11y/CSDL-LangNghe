using LangNghe.Application.Common;
using LangNghe.Application.Features.Village.Dtos;
using LangNghe.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Application.Features.Village.Queries;

/// <summary>
/// Thống kê tổng quan làng nghề cho các thẻ KPI trên trang quản lý.
/// Nhận cùng bộ tham số lọc như API lấy danh sách để số liệu thay đổi linh hoạt theo bộ lọc.
/// </summary>
public record GetVillageStatsQuery(VillageFilterDto Dto) : IRequest<ApiResponse<VillageStatsDto>>;

/// <summary>
/// DTO chứa các chỉ số thống kê làng nghề.
/// </summary>
public record VillageStatsDto(
    int TotalVillages,
    int ActiveVillages,
    int PendingVillages,
    int PublishedVillages
);

public class GetVillageStatsQueryHandler : IRequestHandler<GetVillageStatsQuery, ApiResponse<VillageStatsDto>>
{
    private readonly ILangNgheDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public GetVillageStatsQueryHandler(ILangNgheDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<ApiResponse<VillageStatsDto>> Handle(GetVillageStatsQuery request, CancellationToken cancellationToken)
    {
        var filter = request.Dto;
        var query = _context.CraftVillages.AsNoTracking().AsQueryable()
            .ApplyDataScopeFilter(_currentUserService)
            .ApplyVillageFilters(filter);

        var totalVillages = await query.CountAsync(cancellationToken);

        // Status của CraftVillage: 0 = Bản nháp, 1 = Hoạt động (đã công bố), 2 = Tạm ngừng.
        var activeVillages = await query
            .CountAsync(v => v.Status == 1, cancellationToken);

        var pendingVillages = await query
            .CountAsync(v => v.Status == 0, cancellationToken);

        // Đã công bố (cờ IsPublished độc lập với Status)
        var publishedVillages = await query
            .CountAsync(v => v.IsPublished, cancellationToken);

        var dto = new VillageStatsDto(totalVillages, activeVillages, pendingVillages, publishedVillages);
        return ApiResponse<VillageStatsDto>.Ok(dto);
    }
}
