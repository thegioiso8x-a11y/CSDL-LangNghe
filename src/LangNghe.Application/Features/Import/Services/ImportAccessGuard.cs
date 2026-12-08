using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;

namespace LangNghe.Application.Features.Import.Services;

/// <summary>
/// Kiểm soát quyền truy cập một lô import theo DataScope/RegionId (chống IDOR).
/// </summary>
public static class ImportAccessGuard
{
    public static void EnsureCanAccessBatch(ImportHistory history, ICurrentUserService currentUser)
    {
        var dataScope = currentUser.DataScope;

        // Fail-closed nếu không xác định được phạm vi.
        if (dataScope is null)
            throw new BusinessException("Không xác định được phạm vi dữ liệu (DataScope) của tài khoản đang đăng nhập");

        if (dataScope == 1)
            return;

        if (dataScope is not (2 or 3) || !currentUser.RegionId.HasValue)
            throw new BusinessException("Bạn không có quyền truy cập lô import này");

        var userRegionId = currentUser.RegionId.Value;

        if (dataScope == 2)
        {
            // Tỉnh: batch do chính Tỉnh upload HOẶC do Xã thuộc Tỉnh upload.
            if (history.UploadedByRegionId == userRegionId)
                return;

            if (history.UploadedByRegion != null && history.UploadedByRegion.ParentId == userRegionId)
                return;

            throw new BusinessException("Bạn không có quyền truy cập lô import này");
        }

        // Xã: chỉ batch do chính Xã upload.
        if (history.UploadedByRegionId == userRegionId)
            return;

        throw new BusinessException("Bạn không có quyền truy cập lô import này");
    }
}
