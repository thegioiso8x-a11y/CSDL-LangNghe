using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Infrastructure.Services;

public class VillageOwnershipService : IVillageOwnershipService
{
    private readonly ICurrentUserService _currentUser;
    private readonly ILangNgheDbContext _context;

    public VillageOwnershipService(ICurrentUserService currentUser, ILangNgheDbContext context)
    {
        _currentUser = currentUser;
        _context = context;
    }

    public async Task ValidateCreateAsync(int regionId, string villageCode, CancellationToken ct)
    {
        var dataScope = ResolveDataScope();
        var userRegionId = _currentUser.RegionId;

        // TW: không check
        if (dataScope == 1) return;
        
        // Lấy region đích
        var region = await _context.Regions.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == regionId, ct)
            ?? throw new BusinessException("Xã/phường không tồn tại");
        
        if (region.LevelType != 2)
            throw new BusinessException("Làng nghề phải thuộc cấp Xã/Phường");
        
        if (string.IsNullOrEmpty(villageCode) || villageCode.Length < 2)
            throw new BusinessException("Mã làng nghề không hợp lệ");
            
        // 2 số đầu VillageCode = mã tỉnh
        var provinceCodeInVillage = villageCode.Substring(0, 2);
        
        if (dataScope == 2)  // Tỉnh
        {
            if (userRegionId != region.ParentId)
                throw new BusinessException("Bạn chỉ được tạo làng nghề thuộc tỉnh mình quản lý");
            
            var province = await _context.Regions.AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == userRegionId, ct)
                ?? throw new BusinessException("Tỉnh không tồn tại");
                
            if (province.RegionCode != provinceCodeInVillage)
                throw new BusinessException($"2 số đầu mã LN phải khớp mã tỉnh ({province.RegionCode})");
        }
        else if (dataScope == 3)  // Xã
        {
            if (userRegionId != regionId)
                throw new BusinessException("Bạn chỉ được tạo làng nghề thuộc xã mình quản lý");
            
            var myCommune = await _context.Regions.AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == userRegionId, ct)
                ?? throw new BusinessException("Xã không tồn tại");
                
            if (myCommune.ParentId == null)
                throw new BusinessException("Xã không thuộc tỉnh nào");
                
            var myProvince = await _context.Regions.AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == myCommune.ParentId, ct)
                ?? throw new BusinessException("Tỉnh không tồn tại");

            if (myProvince.RegionCode != provinceCodeInVillage)
                throw new BusinessException($"2 số đầu mã LN phải khớp mã tỉnh ({myProvince.RegionCode})");
        }
    }

    public async Task ValidateVillageAccessAsync(int craftVillageId, CancellationToken ct)
    {
        var dataScope = ResolveDataScope();
        var userRegionId = _currentUser.RegionId;

        if (dataScope == 1) return;

        var village = await _context.CraftVillages
            .AsNoTracking()
            .Include(v => v.Region)
            .FirstOrDefaultAsync(v => v.Id == craftVillageId, ct);

        if (village == null)
            throw new NotFoundException("CraftVillage", craftVillageId);

        if (dataScope == 2) // Tỉnh
        {
            // Thiếu RegionId hoặc xã "mồ côi" (ParentId null) đều không được coi là khớp.
            if (!userRegionId.HasValue || village.Region?.ParentId is null || village.Region.ParentId != userRegionId)
                throw new BusinessException("Bạn không có quyền truy cập làng nghề này");
        }
        else if (dataScope == 3) // Xã
        {
            if (village.RegionId != userRegionId)
                throw new BusinessException("Bạn không có quyền truy cập làng nghề này");
        }
    }

    /// <summary>
    /// Đọc DataScope và chặn fail-closed khi thiếu/không hợp lệ (thay vì coi như TW).
    /// </summary>
    private int ResolveDataScope()
    {
        var dataScope = _currentUser.DataScope;
        if (dataScope is null)
            throw new BusinessException("Không xác định được phạm vi dữ liệu (DataScope) của tài khoản đang đăng nhập");

        if (dataScope is not (1 or 2 or 3))
            throw new BusinessException("Phạm vi dữ liệu (DataScope) không hợp lệ");

        return dataScope.Value;
    }
}
