using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;

namespace LangNghe.Tests.TestSupport;

/// <summary>
/// Spy cho IVillageOwnershipService: ghi lại các lần gọi và cho phép mô phỏng bị từ chối.
/// </summary>
public sealed class SpyVillageOwnershipService : IVillageOwnershipService
{
    public List<int> VillageAccessCalls { get; } = new();
    public List<(int RegionId, string VillageCode)> CreateCalls { get; } = new();

    /// <summary>Trả về true để ném BusinessException cho làng nghề tương ứng.</summary>
    public Func<int, bool>? DenyVillageAccessWhen { get; set; }
    public bool DenyCreate { get; set; }

    public Task ValidateCreateAsync(int regionId, string villageCode, CancellationToken ct)
    {
        CreateCalls.Add((regionId, villageCode));
        if (DenyCreate)
            throw new BusinessException("Bạn không có quyền trên địa bàn đích");
        return Task.CompletedTask;
    }

    public Task ValidateVillageAccessAsync(int craftVillageId, CancellationToken ct)
    {
        VillageAccessCalls.Add(craftVillageId);
        if (DenyVillageAccessWhen?.Invoke(craftVillageId) == true)
            throw new BusinessException("Bạn không có quyền truy cập làng nghề này");
        return Task.CompletedTask;
    }
}
