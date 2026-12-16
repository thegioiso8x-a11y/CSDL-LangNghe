using System.Text.RegularExpressions;
using ClosedXML.Excel;
using LangNghe.Application.Features.Import.Constants;
using LangNghe.Application.Features.Region.Dtos;
using LangNghe.Application.Features.Region.Interfaces;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using RegionEntity = LangNghe.Domain.Entities.Region;

namespace LangNghe.Application.Features.Region.Services;

/// <summary>Đọc, validate và import địa bàn hành chính (Tỉnh → Xã) từ file Excel DS Xa_2026.</summary>
public class RegionImportService : IRegionImportService
{
    private const string SheetName = "DS Xa_2026";

    private readonly ILangNgheDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public RegionImportService(ILangNgheDbContext context, ICurrentUserService currentUser)
        => (_context, _currentUser) = (context, currentUser);

    public async Task<RegionImportPreviewDto> PreviewAsync(Stream stream, string importMode, CancellationToken cancellationToken)
    {
        ValidateMode(importMode);
        EnsureTwOnly();
        var rows = ReadRows(stream);
        var validation = await ValidateRowsAsync(rows, importMode, cancellationToken);
        return new RegionImportPreviewDto(
            validation.Count,
            validation.Count(x => x.IsValid),
            validation.Count(x => !x.IsValid),
            validation.Select(x => x.Preview).ToList());
    }

    public async Task<RegionImportResultDto> ImportAsync(Stream stream, string fileName, long fileSizeBytes, string importMode, CancellationToken cancellationToken)
    {
        ValidateMode(importMode);
        EnsureTwOnly();
        var parsedRows = ReadRows(stream);
        var validation = await ValidateRowsAsync(parsedRows, importMode, cancellationToken);
        var errors = validation.Where(x => !x.IsValid)
            .Select(x => new RegionImportErrorDto(x.Row.RowNumber, x.Row.MaXa, string.Join("; ", x.Errors)))
            .ToList();

        if (validation.Count == 0)
            throw new BusinessException("File không có dữ liệu địa bàn");
        if (errors.Count > validation.Count * 0.1)
            throw new BusinessException($"Vượt ngưỡng lỗi 10% ({errors.Count}/{validation.Count} dòng lỗi) — không import để đảm bảo an toàn");

        var validRows = validation.Where(x => x.IsValid).ToList();
        var now = DateTime.UtcNow;

        // Tỉnh được suy ra từ các dòng hợp lệ: mỗi maTinh lấy tenTinh đầu tiên gặp.
        var provinces = validRows
            .GroupBy(x => x.Row.MaTinh, StringComparer.OrdinalIgnoreCase)
            .Select(g => new ProvinceInput(g.Key, g.Select(x => x.Row.TenTinh).First()))
            .ToList();

        var allCodes = provinces.Select(x => x.Code)
            .Concat(validRows.Select(x => x.Row.MaXa))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var trackedRegions = await _context.Regions.AsTracking()
            .Where(x => allCodes.Contains(x.RegionCode))
            .ToListAsync(cancellationToken);
        var regionByCode = trackedRegions.ToDictionary(x => x.RegionCode, StringComparer.OrdinalIgnoreCase);

        var insertedRows = 0;
        var updatedRows = 0;

        // ===== Pha 1: upsert toàn bộ Tỉnh (LevelType = 1, ParentId = null, IsActive = true) =====
        var provinceIdByCode = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var province in provinces)
        {
            if (regionByCode.TryGetValue(province.Code, out var existing))
            {
                if (importMode != ImportMode.INSERT_ONLY)
                {
                    existing.Name = province.Name;
                    existing.LevelType = 1;
                    existing.ParentId = null;
                    existing.IsActive = true;
                    existing.UpdatedAt = now;
                    updatedRows++;
                }

                if (existing.Id > 0)
                    provinceIdByCode[province.Code] = existing.Id;
            }
            else
            {
                if (importMode == ImportMode.UPDATE_ONLY)
                    continue;

                var created = new RegionEntity
                {
                    RegionCode = province.Code,
                    Name = province.Name,
                    LevelType = 1,
                    ParentId = null,
                    IsActive = true,
                    CreatedAt = now
                };
                _context.Regions.Add(created);
                regionByCode[province.Code] = created;
                insertedRows++;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        // Sau Pha 1, các Tỉnh mới đã có Id — nạp lại map mã Tỉnh → Id.
        var provinceRows = await _context.Regions.AsNoTracking()
            .Where(x => x.LevelType == 1 && provinces.Select(p => p.Code).Contains(x.RegionCode))
            .Select(x => new { x.Id, x.RegionCode })
            .ToListAsync(cancellationToken);
        foreach (var p in provinceRows)
            provinceIdByCode[p.RegionCode] = p.Id;

        // ===== Pha 2: upsert toàn bộ Xã (LevelType = 2, ParentId = Id Tỉnh, IsActive = true) =====
        foreach (var item in validRows)
        {
            var row = item.Row;
            if (!provinceIdByCode.TryGetValue(row.MaTinh, out var parentId))
                continue;

            if (regionByCode.TryGetValue(row.MaXa, out var existing))
            {
                if (importMode == ImportMode.INSERT_ONLY)
                    continue;

                existing.Name = row.TenXa;
                existing.LevelType = 2;
                existing.ParentId = parentId;
                existing.IsActive = true;
                existing.UpdatedAt = now;
                updatedRows++;
            }
            else
            {
                if (importMode == ImportMode.UPDATE_ONLY)
                    continue;

                var created = new RegionEntity
                {
                    RegionCode = row.MaXa,
                    Name = row.TenXa,
                    LevelType = 2,
                    RegionType = "Xã",
                    ParentId = parentId,
                    IsActive = true,
                    CreatedAt = now
                };
                _context.Regions.Add(created);
                regionByCode[row.MaXa] = created;
                insertedRows++;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return new RegionImportResultDto(validation.Count, insertedRows, updatedRows, errors.Count, errors);
    }

    /// <summary>Sinh file Excel mẫu sheet DS Xa_2026 với 2 dòng dữ liệu thật từ Dim_Regions.</summary>
    public async Task<byte[]> CreateTemplateAsync(CancellationToken cancellationToken)
    {
        EnsureTwOnly();
        var communes = await _context.Regions.AsNoTracking()
            .Where(x => x.LevelType == 2 && x.IsActive && x.ParentId != null)
            .OrderBy(x => x.RegionCode)
            .Take(2)
            .ToListAsync(cancellationToken);

        if (communes.Count == 0)
            throw new BusinessException("Không tìm thấy địa bàn cấp Xã nào trong hệ thống để sinh file mẫu");

        var parentIds = communes.Where(x => x.ParentId.HasValue).Select(x => x.ParentId!.Value).Distinct().ToList();
        var provinces = await _context.Regions.AsNoTracking()
            .Where(x => parentIds.Contains(x.Id))
            .ToListAsync(cancellationToken);
        var provinceById = provinces.ToDictionary(x => x.Id);

        using var workbook = CreateWorkbook();
        var ws = workbook.Worksheets.Add(SheetName);

        string[] headers = ["TT", "maTinh", "tenTinh", "maXa", "tenXa"];
        for (var i = 0; i < headers.Length; i++)
            ws.Cell(1, i + 1).Value = headers[i];
        StyleHeader(ws, 1, headers.Length);

        // Cột maTinh (2) và maXa (4) giữ dạng Text để không mất số 0 đầu.
        ws.Column(2).Style.NumberFormat.Format = "@";
        ws.Column(4).Style.NumberFormat.Format = "@";

        var rowIdx = 2;
        var tt = 1;
        foreach (var commune in communes)
        {
            var province = commune.ParentId.HasValue ? provinceById.GetValueOrDefault(commune.ParentId.Value) : null;
            ws.Cell(rowIdx, 1).Value = tt;
            ws.Cell(rowIdx, 2).Value = province?.RegionCode ?? string.Empty;
            ws.Cell(rowIdx, 3).Value = province?.Name ?? string.Empty;
            ws.Cell(rowIdx, 4).Value = commune.RegionCode;
            ws.Cell(rowIdx, 5).Value = commune.Name;
            rowIdx++;
            tt++;
        }

        ws.Columns().AdjustToContents();
        ws.Column(3).Width = Math.Max(ws.Column(3).Width, 24);
        ws.Column(5).Width = Math.Max(ws.Column(5).Width, 30);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private async Task<List<ValidatedRow>> ValidateRowsAsync(List<RawRow> rows, string importMode, CancellationToken cancellationToken)
    {
        var allRegions = await _context.Regions.AsNoTracking()
            .Select(x => new { x.RegionCode, x.LevelType })
            .ToListAsync(cancellationToken);
        var existingCodes = allRegions.ToDictionary(x => x.RegionCode, x => x.LevelType, StringComparer.OrdinalIgnoreCase);
        var dbProvinceCodes = new HashSet<string>(
            allRegions.Where(x => x.LevelType == 1).Select(x => x.RegionCode),
            StringComparer.OrdinalIgnoreCase);

        var fileProvinceCodes = new HashSet<string>(
            rows.Where(x => !string.IsNullOrEmpty(x.MaTinh) && !string.IsNullOrEmpty(x.TenTinh))
                .Select(x => x.MaTinh),
            StringComparer.OrdinalIgnoreCase);

        var seenMaXa = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<ValidatedRow>();

        foreach (var row in rows)
        {
            var errors = new List<string>();

            if (string.IsNullOrEmpty(row.MaTinh))
                errors.Add("maTinh là bắt buộc");
            else if (!Regex.IsMatch(row.MaTinh, @"^\d+$"))
                errors.Add("maTinh chỉ được gồm chữ số");

            if (string.IsNullOrEmpty(row.TenTinh))
                errors.Add("tenTinh là bắt buộc");

            if (string.IsNullOrEmpty(row.MaXa))
                errors.Add("maXa là bắt buộc");
            else if (!Regex.IsMatch(row.MaXa, @"^\d+$"))
                errors.Add("maXa chỉ được gồm chữ số");
            else if (!seenMaXa.Add(row.MaXa))
                errors.Add("maXa bị trùng trong file");

            if (string.IsNullOrEmpty(row.TenXa))
                errors.Add("tenXa là bắt buộc");

            if (!string.IsNullOrEmpty(row.MaTinh) && Regex.IsMatch(row.MaTinh, @"^\d+$"))
            {
                var provinceAvailable = fileProvinceCodes.Contains(row.MaTinh) || dbProvinceCodes.Contains(row.MaTinh);
                if (!provinceAvailable)
                    errors.Add($"maTinh không tồn tại trong file hoặc hệ thống: {row.MaTinh}");

                if (importMode == ImportMode.UPDATE_ONLY && !dbProvinceCodes.Contains(row.MaTinh))
                    errors.Add($"Tỉnh chưa tồn tại để cập nhật: {row.MaTinh}");
            }

            var exists = !string.IsNullOrEmpty(row.MaXa) && existingCodes.ContainsKey(row.MaXa);
            if (importMode == ImportMode.INSERT_ONLY && exists)
                errors.Add("maXa đã tồn tại");
            if (importMode == ImportMode.UPDATE_ONLY && !exists)
                errors.Add("maXa chưa tồn tại");

            result.Add(new ValidatedRow(
                row,
                errors,
                new RegionImportRowDto(row.RowNumber, row.MaTinh, row.TenTinh, row.MaXa, row.TenXa, errors.Count == 0, errors)));
        }

        return result;
    }

    private static List<RawRow> ReadRows(Stream stream)
    {
        if (stream.CanSeek) stream.Position = 0;
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheets.FirstOrDefault(w => string.Equals(w.Name, SheetName, StringComparison.OrdinalIgnoreCase))
            ?? workbook.Worksheets.FirstOrDefault()
            ?? throw new BusinessException("File Excel không có worksheet");

        var lastCol = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
        if (lastCol == 0)
            throw new BusinessException("File Excel không có dữ liệu");

        // Tự dò dòng header chứa "maXa" (hỗ trợ dòng 1 và dòng 2).
        var headerRow = 0;
        for (var r = 1; r <= 2; r++)
        {
            for (var c = 1; c <= lastCol; c++)
            {
                var text = sheet.Cell(r, c).GetString()?.Trim();
                if (string.Equals(text, "maXa", StringComparison.OrdinalIgnoreCase))
                {
                    headerRow = r;
                    break;
                }
            }

            if (headerRow != 0) break;
        }

        if (headerRow == 0)
            throw new BusinessException("Không tìm thấy dòng header chứa 'maXa' (hỗ trợ dòng 1 hoặc dòng 2)");

        var cols = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var c = 1; c <= lastCol; c++)
        {
            var header = sheet.Cell(headerRow, c).GetString()?.Trim();
            if (string.IsNullOrEmpty(header)) continue;
            if (header.Equals("maTinh", StringComparison.OrdinalIgnoreCase)) cols.TryAdd("MaTinh", c);
            else if (header.Equals("tenTinh", StringComparison.OrdinalIgnoreCase)) cols.TryAdd("TenTinh", c);
            else if (header.Equals("maXa", StringComparison.OrdinalIgnoreCase)) cols.TryAdd("MaXa", c);
            else if (header.Equals("tenXa", StringComparison.OrdinalIgnoreCase)) cols.TryAdd("TenXa", c);
        }

        var rows = new List<RawRow>();
        for (var r = headerRow + 1; r <= lastRow; r++)
        {
            var row = sheet.Row(r);
            var maTinh = NormalizeCode(GetCellText(row, cols, "MaTinh"), 2);
            var tenTinh = GetCellText(row, cols, "TenTinh");
            var maXa = NormalizeCode(GetCellText(row, cols, "MaXa"), 5);
            var tenXa = GetCellText(row, cols, "TenXa");
            if (string.IsNullOrEmpty(maTinh) && string.IsNullOrEmpty(tenTinh) && string.IsNullOrEmpty(maXa) && string.IsNullOrEmpty(tenXa))
                continue;
            rows.Add(new RawRow(r, maTinh, tenTinh, maXa, tenXa));
        }

        return rows;
    }

    private static string GetCellText(IXLRow row, Dictionary<string, int> cols, string field)
    {
        if (!cols.TryGetValue(field, out var c)) return string.Empty;
        var cell = row.Cell(c);
        if (cell.IsEmpty()) return string.Empty;
        return cell.GetString().Trim();
    }

    /// <summary>Chuẩn hóa mã: "1" → "01", "4" → "00004" (PadLeft theo độ rộng).</summary>
    private static string NormalizeCode(string value, int width)
    {
        var text = value.Trim();
        if (text.Length == 0) return text;
        if (text.All(char.IsDigit) && text.Length < width)
            return text.PadLeft(width, '0');
        return text;
    }

    private static void ValidateMode(string importMode)
    {
        if (importMode != ImportMode.INSERT_ONLY && importMode != ImportMode.UPDATE_ONLY && importMode != ImportMode.UPSERT)
            throw new BusinessException("Import mode không hợp lệ");
    }

    /// <summary>Chỉ tài khoản TW (DataScope = 1) được phép import địa bàn; fail-closed.</summary>
    private void EnsureTwOnly()
    {
        var dataScope = _currentUser.DataScope;
        if (dataScope is null)
            throw new BusinessException("Không xác định được phạm vi dữ liệu (DataScope) của tài khoản đang đăng nhập");
        if (dataScope != 1)
            throw new BusinessException("Chỉ tài khoản Trung ương (DataScope = 1) được phép import địa bàn hành chính");
    }

    private static XLWorkbook CreateWorkbook()
    {
        var workbook = new XLWorkbook();
        var fixedDate = new DateTime(2026, 1, 1);
        workbook.Properties.Created = fixedDate;
        workbook.Properties.Modified = fixedDate;
        return workbook;
    }

    private static void StyleHeader(IXLWorksheet ws, int headerRow, int columnCount)
    {
        var headerRange = ws.Range(headerRow, 1, headerRow, columnCount);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    private sealed record ProvinceInput(string Code, string Name);

    private sealed record RawRow(int RowNumber, string MaTinh, string TenTinh, string MaXa, string TenXa);

    private sealed record ValidatedRow(RawRow Row, List<string> Errors, RegionImportRowDto Preview)
    {
        public bool IsValid => Errors.Count == 0;
    }
}
