using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LangNghe.Application.Features.Village.Interfaces;
using LangNghe.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Application.Features.Village.Services;

public class VillageIdentifierGenerator : IVillageIdentifierGenerator
{
    private const string UniqueIndexName = "UX_Dim_CraftVillages_IdentifierCode";
    private const int MaxCodeLength = 30;

    private readonly ILangNgheDbContext _context;

    public VillageIdentifierGenerator(ILangNgheDbContext context)
    {
        _context = context;
    }

    public async Task<string?> GenerateAsync(int? regionId, int? industryGroupId, int? excludeVillageId, CancellationToken cancellationToken = default)
    {
        if (!regionId.HasValue || !industryGroupId.HasValue)
            return null;

        var region = await _context.Regions.AsNoTracking()
            .Where(r => r.Id == regionId.Value)
            .Select(r => new
            {
                r.RegionCode,
                r.ParentId,
                ParentCode = r.Parent != null ? r.Parent.RegionCode : null
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (region == null || region.ParentId == null)
            return null;

        if (!TryNormalizeRegionCode(region.ParentCode, 2, out var maTinh)
            || !TryNormalizeRegionCode(region.RegionCode, 5, out var maXa))
            return null;

        var prefix = $"{maTinh}-{maXa}-{industryGroupId.Value}-";

        var persistedCodes = await _context.CraftVillages.AsNoTracking()
            .Where(v => v.IdentifierCode != null && v.IdentifierCode.StartsWith(prefix))
            .Where(v => !excludeVillageId.HasValue || v.Id != excludeVillageId.Value)
            .Select(v => v.IdentifierCode!)
            .ToListAsync(cancellationToken);

        var trackedCodes = _context.CraftVillages.Local
            .Where(v => v.IdentifierCode != null && v.IdentifierCode.StartsWith(prefix, StringComparison.Ordinal))
            .Where(v => !excludeVillageId.HasValue || v.Id != excludeVillageId.Value)
            .Select(v => v.IdentifierCode!);

        var maxStt = 0;
        foreach (var code in persistedCodes.Concat(trackedCodes))
        {
            if (code.Length <= prefix.Length)
                continue;

            if (int.TryParse(code[prefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var stt) && stt > maxStt)
                maxStt = stt;
        }

        var nextStt = maxStt + 1;
        var identifierCode = $"{prefix}{nextStt.ToString("D3", CultureInfo.InvariantCulture)}";
        return identifierCode.Length <= MaxCodeLength ? identifierCode : null;
    }

    /// <summary>Kiểm tra exception có phải lỗi trùng filtered unique index của IdentifierCode.</summary>
    public static bool IsIdentifierCodeConflict(DbUpdateException ex)
    {
        for (Exception? current = ex; current != null; current = current.InnerException)
        {
            if (current.Message.Contains(UniqueIndexName, StringComparison.OrdinalIgnoreCase)
                || current.Message.Contains("IdentifierCode", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static bool TryNormalizeRegionCode(string? rawCode, int maxLength, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(rawCode))
            return false;

        var code = rawCode.Trim();
        if (code.Length == 0 || code.Length > maxLength || !code.All(char.IsAsciiDigit))
            return false;

        normalized = code.PadLeft(maxLength, '0');
        return true;
    }
}
