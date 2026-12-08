using System.Linq;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;

namespace LangNghe.Application.Common;

/// <summary>
/// Extension method áp dụng bộ lọc Data Scope (phân quyền theo địa bàn) một cách tường minh.
/// Thay thế cho Global Query Filter (vốn bị cache trong OnModelCreating).
/// Quy ước (fail-closed):
///  - DataScope == 1 (TW): không lọc (thấy tất cả).
///  - DataScope == 2 (Tỉnh): chỉ dữ liệu thuộc các Xã có Tỉnh mẹ = RegionId của user.
///  - DataScope == 3 (Xã): chỉ dữ liệu thuộc đúng Xã = RegionId của user.
///  - DataScope null hoặc ngoài 1/2/3: ném BusinessException, không trả dữ liệu.
/// </summary>
public static class QueryableExtensions
{
    /// <summary>Áp dụng Data Scope cho danh sách Làng nghề.</summary>
    public static IQueryable<CraftVillage> ApplyDataScopeFilter(
        this IQueryable<CraftVillage> query,
        ICurrentUserService currentUserService)
    {
        var dataScope = ResolveDataScope(currentUserService);
        var userRegionId = currentUserService.RegionId;

        if (dataScope == 1)
            return query;

        if (dataScope == 2)
            return query.Where(x => x.Region != null && x.Region.ParentId == userRegionId);

        if (dataScope == 3)
            return query.Where(x => x.RegionId == userRegionId);

        return query;
    }

    /// <summary>Áp dụng Data Scope cho danh sách Sản phẩm (lọc qua CraftVillage).</summary>
    public static IQueryable<Product> ApplyDataScopeFilter(
        this IQueryable<Product> query,
        ICurrentUserService currentUserService)
    {
        var dataScope = ResolveDataScope(currentUserService);
        var userRegionId = currentUserService.RegionId;

        if (dataScope == 1)
            return query;

        if (dataScope == 2)
            return query.Where(x => x.CraftVillage != null
                && x.CraftVillage.Region != null
                && x.CraftVillage.Region.ParentId == userRegionId);

        if (dataScope == 3)
            return query.Where(x => x.CraftVillage != null && x.CraftVillage.RegionId == userRegionId);

        return query;
    }

    /// <summary>Áp dụng Data Scope cho danh sách Nghệ nhân (lọc qua CraftVillage).</summary>
    public static IQueryable<Artisan> ApplyDataScopeFilter(
        this IQueryable<Artisan> query,
        ICurrentUserService currentUserService)
    {
        var dataScope = ResolveDataScope(currentUserService);
        var userRegionId = currentUserService.RegionId;

        if (dataScope == 1)
            return query;

        if (dataScope == 2)
            return query.Where(x => x.CraftVillage != null
                && x.CraftVillage.Region != null
                && x.CraftVillage.Region.ParentId == userRegionId);

        if (dataScope == 3)
            return query.Where(x => x.CraftVillage != null && x.CraftVillage.RegionId == userRegionId);

        return query;
    }

    /// <summary>
    /// Áp dụng Data Scope cho danh sách Chỉ tiêu định kỳ.
    /// VillagePeriodicMetric có sẵn ProvinceId/CommuneId trực tiếp nên lọc trực tiếp (không cần join).
    /// </summary>
    public static IQueryable<VillagePeriodicMetric> ApplyDataScopeFilter(
        this IQueryable<VillagePeriodicMetric> query,
        ICurrentUserService currentUserService)
    {
        var dataScope = ResolveDataScope(currentUserService);
        var userRegionId = currentUserService.RegionId;

        if (dataScope == 1)
            return query;

        if (dataScope == 2)
            return query.Where(x => x.ProvinceId == userRegionId);

        if (dataScope == 3)
            return query.Where(x => x.CommuneId == userRegionId);

        return query;
    }

    /// <summary>
    /// Áp dụng Data Scope cho danh sách Hồ sơ trình duyệt (SubmissionWorkflow).
    /// Lọc qua CraftVillage:
    ///  - DataScope == 2 (Tỉnh): CraftVillage.Region.ParentId == userRegionId.
    ///  - DataScope == 3 (Xã): CraftVillage.RegionId == userRegionId (KHÔNG dùng ParentId).
    /// </summary>
    public static IQueryable<SubmissionWorkflow> ApplyDataScopeFilter(
        this IQueryable<SubmissionWorkflow> query,
        ICurrentUserService currentUserService)
    {
        var dataScope = ResolveDataScope(currentUserService);
        var userRegionId = currentUserService.RegionId;

        if (dataScope == 1)
            return query;

        if (dataScope == 2)
            return query.Where(x => x.CraftVillage != null
                && x.CraftVillage.Region != null
                && x.CraftVillage.Region.ParentId == userRegionId);

        if (dataScope == 3)
            return query.Where(x => x.CraftVillage != null && x.CraftVillage.RegionId == userRegionId);

        return query;
    }

    /// <summary>
    /// Đọc DataScope và chặn fail-closed khi thiếu/không hợp lệ.
    /// </summary>
    private static int ResolveDataScope(ICurrentUserService currentUserService)
    {
        var dataScope = currentUserService.DataScope;
        if (dataScope is null)
            throw new BusinessException("Không xác định được phạm vi dữ liệu (DataScope) của tài khoản đang đăng nhập");

        if (dataScope is not (1 or 2 or 3))
            throw new BusinessException("Phạm vi dữ liệu (DataScope) không hợp lệ");

        return dataScope.Value;
    }
}
