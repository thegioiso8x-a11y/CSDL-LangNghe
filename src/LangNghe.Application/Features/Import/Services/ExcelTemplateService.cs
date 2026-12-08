using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ClosedXML.Excel;
using LangNghe.Application.Common;
using LangNghe.Application.Features.Import.Constants;
using LangNghe.Application.Features.Import.Interfaces;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using RegionEntity = LangNghe.Domain.Entities.Region;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Application.Features.Import.Services;

/// <summary>
/// Service xử lý template excel
/// </summary>
public class ExcelTemplateService : IExcelTemplateService
{
    private readonly ILangNgheDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public ExcelTemplateService(ILangNgheDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<List<ImportTemplateConfig>> GetTemplateConfigsAsync(string templateCode, CancellationToken ct)
    {
        return await _context.ImportTemplateConfigs
            .AsNoTracking()
            .Where(x => x.TemplateCode == templateCode && x.IsActive)
            .OrderBy(x => x.FieldOrder)
            .ToListAsync(ct);
    }

    public async Task<string> DetectTemplateAsync(Stream stream, CancellationToken ct)
    {
        var allConfigs = await _context.ImportTemplateConfigs
            .AsNoTracking()
            .Where(x => x.IsActive)
            .ToListAsync(ct);

        if (!allConfigs.Any())
            return string.Empty;

        var allExpectedHeaders = allConfigs.Select(x => x.ExcelColumnHeader.Trim().ToLowerInvariant()).Distinct().ToList();
        var actualHeaders = GetHeadersFromStream(stream, allExpectedHeaders);
        if (!actualHeaders.Any())
            return string.Empty;

        var groupedConfigs = allConfigs.GroupBy(x => x.TemplateCode);
        
        string bestMatchTemplate = string.Empty;
        int maxMatchCount = -1;

        foreach (var group in groupedConfigs)
        {
            var expectedHeaders = group.Select(x => x.ExcelColumnHeader.Trim().ToLowerInvariant()).ToList();
            var matchCount = actualHeaders.Count(h => expectedHeaders.Contains(h.Trim().ToLowerInvariant()));

            if (matchCount > maxMatchCount)
            {
                maxMatchCount = matchCount;
                bestMatchTemplate = group.Key;
            }
        }

        return maxMatchCount > 0 ? bestMatchTemplate : string.Empty;
    }

    public async Task<bool> ValidateHeadersAsync(Stream stream, string templateCode, CancellationToken ct)
    {
        var configs = await GetTemplateConfigsAsync(templateCode, ct);
        var requiredHeaders = configs.Where(x => x.IsRequired)
                                     .Select(x => x.ExcelColumnHeader.Trim().ToLowerInvariant())
                                     .ToList();

        if (!requiredHeaders.Any())
            return true;

        var actualHeaders = GetHeadersFromStream(stream, requiredHeaders).Select(x => x.Trim().ToLowerInvariant()).ToList();

        foreach (var requiredHeader in requiredHeaders)
        {
            if (!actualHeaders.Contains(requiredHeader))
            {
                return false;
            }
        }

        return true;
    }

    private List<string> GetHeadersFromStream(Stream stream, List<string>? expectedHeaders = null)
    {
        var headers = new List<string>();
        try
        {
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }
            
            using var workbook = new XLWorkbook(stream);
            
            IXLWorksheet? bestSheet = null;
            int maxMatchCount = 0;
            var expectedSet = expectedHeaders?.Select(h => h.Trim().ToLowerInvariant()).ToHashSet();

            foreach (var ws in workbook.Worksheets)
            {
                var firstRow = ws.Row(1);
                var lastCellUsed = firstRow.LastCellUsed();
                if (lastCellUsed == null) continue;

                int matchCount = 0;
                var sheetHeaders = new List<string>();
                for (int i = 1; i <= lastCellUsed.Address.ColumnNumber; i++)
                {
                    var cellValue = firstRow.Cell(i).GetString();
                    sheetHeaders.Add(cellValue ?? string.Empty);
                    if (expectedSet != null && !string.IsNullOrEmpty(cellValue))
                    {
                        if (expectedSet.Contains(cellValue.Trim().ToLowerInvariant()))
                        {
                            matchCount++;
                        }
                    }
                }

                // Nếu không truyền expectedHeaders, chọn Sheet đầu tiên có dữ liệu
                if (expectedSet == null)
                {
                    if (sheetHeaders.Any(h => !string.IsNullOrEmpty(h)))
                    {
                        bestSheet = ws;
                        headers = sheetHeaders;
                        break;
                    }
                }
                else
                {
                    if (matchCount > maxMatchCount)
                    {
                        maxMatchCount = matchCount;
                        bestSheet = ws;
                        headers = sheetHeaders;
                    }
                }
            }

            // Fallback nếu không tìm thấy Sheet nào khớp
            if (bestSheet == null)
            {
                var ws = workbook.Worksheets.FirstOrDefault();
                if (ws != null)
                {
                    var firstRow = ws.Row(1);
                    var lastCellUsed = firstRow.LastCellUsed();
                    if (lastCellUsed != null)
                    {
                        for (int i = 1; i <= lastCellUsed.Address.ColumnNumber; i++)
                        {
                            headers.Add(firstRow.Cell(i).GetString() ?? string.Empty);
                        }
                    }
                }
            }
        }
        catch
        {
            // Ignore parse errors for headers
        }

        return headers;
    }

    /// <summary>
    /// Sinh file Excel mẫu gồm 3 sheet: "Hướng dẫn", "Dữ liệu" và "Danh mục tra cứu" cho template tương ứng.
    /// </summary>
    public async Task<byte[]> GenerateTemplateAsync(string templateCode, CancellationToken ct)
    {
        var configs = await GetTemplateConfigsAsync(templateCode, ct);

        if (configs == null || configs.Count == 0)
            throw new NotFoundException("cấu hình template", templateCode);

        // ===== Dữ liệu mẫu theo đúng phạm vi của user (chống IDOR) =====
        var isMonthly = templateCode == ImportTemplateCode.MONTHLY;
        var dataScope = _currentUserService.DataScope;

        // Fail-closed: không xác định được phạm vi thì không sinh dữ liệu.
        if (dataScope is null)
            throw new BusinessException("Không xác định được phạm vi dữ liệu (DataScope) của tài khoản đang đăng nhập");
        if (dataScope is not (1 or 2 or 3))
            throw new BusinessException("Phạm vi dữ liệu (DataScope) không hợp lệ");

        var userRegionId = _currentUserService.RegionId;
        var communeQuery = _context.Regions
            .AsNoTracking()
            .Where(x => x.LevelType == 2 && x.IsActive);

        if (dataScope == 2)
        {
            if (!userRegionId.HasValue)
                throw new BusinessException("Tài khoản cấp Tỉnh chưa được gán địa bàn (RegionId)");
            communeQuery = communeQuery.Where(x => x.ParentId == userRegionId.Value);
        }
        else if (dataScope == 3)
        {
            if (!userRegionId.HasValue)
                throw new BusinessException("Tài khoản cấp Xã chưa được gán địa bàn (RegionId)");
            communeQuery = communeQuery.Where(x => x.Id == userRegionId.Value);
        }

        communeQuery = communeQuery.OrderBy(x => x.RegionCode);

        // Cấp TW: cap 1.000 xã đầu tiên cho sheet tra cứu để tránh file quá lớn.
        var lookupCommunes = dataScope == 1
            ? await communeQuery.Take(1000).ToListAsync(ct)
            : await communeQuery.ToListAsync(ct);

        var sampleCommunes = lookupCommunes.Take(3).ToList();

        var lookupProvinceIds = lookupCommunes
            .Where(x => x.ParentId.HasValue)
            .Select(x => x.ParentId!.Value)
            .Distinct()
            .ToList();
        var provinceById = await _context.Regions
            .AsNoTracking()
            .Where(x => x.LevelType == 1 && lookupProvinceIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);

        var classifications = await _context.Classifications
            .AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Code)
            .ToListAsync(ct);
        var villageTypes = await _context.VillageTypes
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Code)
            .ToListAsync(ct);
        var industryGroups = await _context.IndustryGroups
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Code)
            .ToListAsync(ct);
        var outputUnits = await _context.OutputUnits
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Code)
            .ToListAsync(ct);
        var exportCategories = await _context.ExportCategories
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Code)
            .ToListAsync(ct);

        var sampleNotes = new List<string>
        {
            $"File mẫu được sinh theo phạm vi dữ liệu của tài khoản đang đăng nhập (DataScope = {dataScope})."
        };
        var sampleRows = new List<TemplateSampleRow>();

        if (isMonthly)
        {
            // MONTHLY cập nhật chỉ tiêu cho làng nghề đã tồn tại -> dùng mã thật trong phạm vi user.
            var realVillages = await _context.CraftVillages
                .AsNoTracking()
                .ApplyDataScopeFilter(_currentUserService)
                .OrderBy(v => v.VillageCode)
                .Take(3)
                .ToListAsync(ct);

            for (var i = 0; i < realVillages.Count; i++)
            {
                var village = realVillages[i];
                sampleRows.Add(new TemplateSampleRow(
                    village.VillageCode,
                    village.Name,
                    string.Empty,
                    village.Address ?? string.Empty,
                    $"2024-{i + 1:D2}"));
            }

            if (sampleRows.Count > 0)
            {
                sampleNotes.Add("Các dòng mẫu dùng làng nghề thật trong phạm vi quản lý (phù hợp chế độ MERGE/UPDATE_ONLY).");
            }
            else
            {
                sampleRows.AddRange(await BuildSyntheticRowsAsync(sampleCommunes, provinceById, isMonthly: true, ct));
                sampleNotes.Add("Chưa có làng nghề nào trong phạm vi quản lý — dùng mã làng nghề mẫu chưa tồn tại trong DB.");
            }
        }
        else
        {
            sampleRows.AddRange(await BuildSyntheticRowsAsync(sampleCommunes, provinceById, isMonthly: false, ct));
            sampleNotes.Add("Mã làng nghề mẫu có 2 số đầu trùng mã Tỉnh và chưa tồn tại trong DB — có thể upload thử ngay.");
        }

        if (sampleRows.Count == 0)
            throw new BusinessException("Không tìm thấy xã/phường nào trong phạm vi quản lý để sinh dữ liệu mẫu");

        if (dataScope == 1 && lookupCommunes.Count >= 1000)
            sampleNotes.Add("Sheet \"Danh mục tra cứu\" chỉ hiển thị tối đa 1.000 xã/phường đầu tiên (toàn quốc).");

        var sampleContext = new SampleContext(
            isMonthly,
            sampleRows,
            classifications.FirstOrDefault()?.Code,
            villageTypes.FirstOrDefault()?.Code,
            industryGroups.FirstOrDefault()?.Code,
            outputUnits.FirstOrDefault()?.Id,
            exportCategories.FirstOrDefault()?.Id);

        using var workbook = new XLWorkbook();

        // ===== Sheet 1: Hướng dẫn =====
        var guideSheet = workbook.Worksheets.Add("Hướng dẫn");
        var titleCell = guideSheet.Cell(1, 1);
        titleCell.Value = $"HƯỚNG DẪN IMPORT LÀNG NGHỀ — TEMPLATE {templateCode} ({configs.Count} CỘT)";
        titleCell.Style.Font.Bold = true;
        titleCell.Style.Font.FontSize = 14;

        var guideLines = new List<string>
        {
            string.Empty,
            "QUY TẮC CHUNG:",
            "- Không thay đổi tên cột ở dòng 1 của sheet \"Dữ liệu\".",
            "- Không để trống các cột bắt buộc (nền hồng nhạt ở sheet \"Dữ liệu\").",
            "- Mỗi dòng dữ liệu tương ứng với một làng nghề.",
            "- File hỗ trợ định dạng .xlsx, dung lượng tối đa 20MB.",
            string.Empty,
            "QUY TẮC DỮ LIỆU:",
            "- RegionId, ClassificationId, VillageTypeId, IndustryGroupId chấp nhận Mã (Code) hoặc ID nội bộ; file mẫu dùng Mã thật trong phạm vi của bạn.",
            "- Ngày công nhận định dạng YYYY-MM-DD (ví dụ: 2020-01-15).",
            "- Cột kiểu bool nhập TRUE/FALSE hoặc 1/0.",
            "- Cột kiểu số nhập số nguyên hoặc số thực, không kèm đơn vị.",
            string.Empty,
            "TRA CỨU MÃ / ID:",
            "- Xem sheet \"Danh mục tra cứu\" (sheet thứ 3) để lấy Mã hoặc ID của Xã/Phường, Phân loại, Loại hình, Nhóm ngành.",
            "- Điền Mã (hoặc ID) vào các cột RegionId, ClassificationId, VillageTypeId, IndustryGroupId ở sheet \"Dữ liệu\".",
            string.Empty,
            "DANH SÁCH CỘT:",
        };

        // Chèn ghi chú phạm vi dữ liệu ngay trước mục "DANH SÁCH CỘT" (phần tử cuối).
        var scopeLines = new List<string> { string.Empty, "PHẠM VI DỮ LIỆU MẪU:" };
        scopeLines.AddRange(sampleNotes.Select(note => "- " + note));
        guideLines.InsertRange(guideLines.Count - 1, scopeLines);

        // Liệt kê chi tiết từng cột
        foreach (var config in configs)
        {
            var required = config.IsRequired ? "[Bắt buộc]" : "[Tùy chọn]";
            var line = $"- {config.ExcelColumnHeader} ({config.FieldName}) — {config.DataType} {required}";
            if (!string.IsNullOrWhiteSpace(config.Description))
                line += $" — {config.Description}";
            guideLines.Add(line);
        }

        for (int i = 0; i < guideLines.Count; i++)
        {
            guideSheet.Cell(i + 2, 1).Value = guideLines[i];
        }
        guideSheet.Columns().AdjustToContents();
        // Cột A rộng cố định để dễ đọc nội dung hướng dẫn
        guideSheet.Column(1).Width = 80;

        // ===== Sheet 2: Dữ liệu =====
        var dataSheet = workbook.Worksheets.Add("Dữ liệu");

        // Dòng 1: header
        for (int i = 0; i < configs.Count; i++)
        {
            var config = configs[i];
            var cell = dataSheet.Cell(1, i + 1);
            cell.Value = config.ExcelColumnHeader;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Fill.BackgroundColor = config.IsRequired ? XLColor.LightPink : XLColor.White;
        }

        dataSheet.Row(1).Height = 20;
        dataSheet.SheetView.FreezeRows(1);

        // Các dòng dữ liệu mẫu (2–3 dòng) theo đúng địa bàn của user.
        for (int rowIndex = 0; rowIndex < sampleRows.Count; rowIndex++)
        {
            for (int i = 0; i < configs.Count; i++)
            {
                var config = configs[i];
                var cell = dataSheet.Cell(rowIndex + 2, i + 1);

                // Cột mã (VillageCode/RegionId) phải là Text để giữ số 0 ở đầu.
                if (IsTextCodeColumn(config.FieldName))
                    cell.Style.NumberFormat.Format = "@";

                cell.Value = BuildSampleValue(config, rowIndex, sampleContext);
            }
        }

        dataSheet.Columns().AdjustToContents();

        // ===== Sheet 3: Danh mục tra cứu (chỉ địa bàn trong phạm vi user) =====
        var lookupSheet = workbook.Worksheets.Add("Danh mục tra cứu");

        var currentRow = 1;

        // Bảng 1: Xã/Phường
        currentRow = WriteLookupTable(
            lookupSheet,
            currentRow,
            "BẢNG 1: XÃ / PHƯỜNG (RegionId)",
            new[] { "ID", "Mã", "Tên", "Tỉnh mẹ" },
            lookupCommunes.Select(x => new[]
            {
                x.Id.ToString(),
                x.RegionCode,
                x.Name,
                x.ParentId.HasValue && provinceById.TryGetValue(x.ParentId.Value, out var province)
                    ? province.Name
                    : string.Empty,
            }).ToList());

        // Bảng 2: Phân loại
        currentRow = WriteLookupTable(
            lookupSheet,
            currentRow,
            "BẢNG 2: PHÂN LOẠI (ClassificationId)",
            new[] { "ID", "Mã", "Tên" },
            classifications.Select(x => new[] { x.Id.ToString(), x.Code, x.Name }).ToList());

        // Bảng 3: Loại hình
        currentRow = WriteLookupTable(
            lookupSheet,
            currentRow,
            "BẢNG 3: LOẠI HÌNH (VillageTypeId)",
            new[] { "ID", "Mã", "Tên" },
            villageTypes.Select(x => new[] { x.Id.ToString(), x.Code, x.Name }).ToList());

        // Bảng 4: Nhóm ngành
        currentRow = WriteLookupTable(
            lookupSheet,
            currentRow,
            "BẢNG 4: NHÓM NGÀNH (IndustryGroupId)",
            new[] { "ID", "Mã", "Tên" },
            industryGroups.Select(x => new[] { x.Id.ToString(), x.Code, x.Name }).ToList());

        // Bảng 5: Đơn vị tính (OutputUnitId)
        currentRow = WriteLookupTable(
            lookupSheet,
            currentRow,
            "BẢNG 5: ĐƠN VỊ TÍNH (OutputUnitId)",
            new[] { "ID", "Mã", "Tên" },
            outputUnits.Select(x => new[] { x.Id.ToString(), x.Code, x.Name }).ToList());

        // Bảng 6: Nhóm mặt hàng xuất khẩu (ExportCategoryId)
        WriteLookupTable(
            lookupSheet,
            currentRow,
            "BẢNG 6: NHÓM MẶT HÀNG XUẤT KHẨU (ExportCategoryId)",
            new[] { "ID", "Mã", "Tên" },
            exportCategories.Select(x => new[] { x.Id.ToString(), x.Code, x.Name }).ToList());

        lookupSheet.Columns().AdjustToContents();

        using var memoryStream = new MemoryStream();
        workbook.SaveAs(memoryStream);
        return memoryStream.ToArray();
    }

    /// <summary>
    /// Vẽ một bảng danh mục tra cứu (tiêu đề + header + dữ liệu) lên sheet, trả về dòng kế tiếp sau bảng.
    /// </summary>
    private static int WriteLookupTable(
        IXLWorksheet sheet,
        int startRow,
        string tableTitle,
        string[] headers,
        List<string[]> rows)
    {
        // Tiêu đề bảng
        var titleCell = sheet.Cell(startRow, 1);
        titleCell.Value = tableTitle;
        titleCell.Style.Font.Bold = true;
        titleCell.Style.Font.FontSize = 12;

        // Header
        var headerRow = startRow + 1;
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = sheet.Cell(headerRow, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        // Dữ liệu
        var dataRow = headerRow + 1;
        foreach (var row in rows)
        {
            for (int i = 0; i < row.Length; i++)
            {
                var cell = sheet.Cell(dataRow, i + 1);
                // Cột 2 ("Mã") luôn là Text để giữ số 0 ở đầu (VD: xã "01576").
                if (i == 1)
                    cell.Style.NumberFormat.Format = "@";
                cell.Value = row[i];
            }
            dataRow++;
        }

        // Trả về dòng bắt đầu của bảng kế tiếp (cách 2 dòng trống)
        return dataRow + 2;
    }

    /// <summary>
    /// Cột mã cần định dạng Text để giữ số 0 ở đầu (VillageCode, RegionId).
    /// </summary>
    private static bool IsTextCodeColumn(string fieldName)
        => fieldName is "VillageCode" or "RegionId" or "RegionCode";

    /// <summary>
    /// Sinh các dòng mẫu với mã làng nghề 6 số: 2 số đầu = mã tỉnh, phần còn lại 99xx chưa tồn tại trong DB.
    /// </summary>
    private async Task<List<TemplateSampleRow>> BuildSyntheticRowsAsync(
        List<RegionEntity> sampleCommunes,
        Dictionary<int, RegionEntity> provinceById,
        bool isMonthly,
        CancellationToken ct)
    {
        var rows = new List<TemplateSampleRow>();
        if (sampleCommunes.Count == 0)
            return rows;

        var prefixes = sampleCommunes
            .Select(commune => ResolveProvinceCode(commune, provinceById))
            .Where(prefix => !string.IsNullOrEmpty(prefix))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        // Nạp sẵn mã làng nghề hiện có theo từng đầu mã tỉnh để tránh trùng.
        var usedCodes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var prefix in prefixes)
        {
            var existingCodes = await _context.CraftVillages
                .AsNoTracking()
                .Where(v => v.VillageCode.StartsWith(prefix))
                .Select(v => v.VillageCode)
                .ToListAsync(ct);

            foreach (var code in existingCodes)
                usedCodes.Add(code);
        }

        // Tham chiếu tên/địa chỉ làng nghề thật cùng xã (nếu có) cho mẫu V1.
        var referencedVillages = new List<CraftVillage>();
        if (!isMonthly)
        {
            var communeIds = sampleCommunes.Select(x => x.Id).ToList();
            referencedVillages = await _context.CraftVillages
                .AsNoTracking()
                .ApplyDataScopeFilter(_currentUserService)
                .Where(v => communeIds.Contains(v.RegionId))
                .OrderBy(v => v.VillageCode)
                .Take(3)
                .ToListAsync(ct);
        }

        foreach (var commune in sampleCommunes)
        {
            var provinceCode = ResolveProvinceCode(commune, provinceById);
            if (string.IsNullOrEmpty(provinceCode))
                continue;

            var sampleCode = FindFreeSampleCode(provinceCode, usedCodes);
            if (sampleCode == null)
                continue;
            usedCodes.Add(sampleCode);

            var reference = referencedVillages.FirstOrDefault(v => v.RegionId == commune.Id);
            var provinceName = commune.ParentId.HasValue && provinceById.TryGetValue(commune.ParentId.Value, out var province)
                ? province.Name
                : string.Empty;

            var name = reference?.Name ?? $"Làng nghề {commune.Name}";
            var address = reference?.Address
                ?? $"Thôn 1, {commune.Name}{(string.IsNullOrEmpty(provinceName) ? string.Empty : ", " + provinceName)}";
            var reportPeriod = isMonthly ? $"2024-{rows.Count + 1:D2}" : "2024";

            rows.Add(new TemplateSampleRow(sampleCode, name, commune.RegionCode, address, reportPeriod));
        }

        return rows;
    }

    private static string ResolveProvinceCode(RegionEntity commune, Dictionary<int, RegionEntity> provinceById)
        => commune.ParentId.HasValue && provinceById.TryGetValue(commune.ParentId.Value, out var province)
            ? province.RegionCode
            : string.Empty;

    private static string? FindFreeSampleCode(string provinceCode, HashSet<string> usedCodes)
    {
        for (var sequence = 9901; sequence <= 9999; sequence++)
        {
            var candidate = provinceCode + sequence.ToString("D4");
            if (!usedCodes.Contains(candidate))
                return candidate;
        }

        return null;
    }

    /// <summary>
    /// Sinh giá trị mẫu cho một ô dựa trên cột cấu hình và dữ liệu thật trong phạm vi user.
    /// </summary>
    private static XLCellValue BuildSampleValue(ImportTemplateConfig config, int rowIndex, SampleContext context)
    {
        var row = context.Rows[Math.Min(rowIndex, context.Rows.Count - 1)];
        var dataType = (config.DataType ?? string.Empty).Trim().ToLowerInvariant();
        var fieldName = (config.FieldName ?? string.Empty).Trim();

        switch (fieldName)
        {
            case "VillageCode": return row.VillageCode;
            case "Name": return row.Name;
            case "RegionId": return row.RegionCode;
            case "Address": return row.Address;
            case "RecognitionDate": return "2020-01-15";
            case "RecognitionDecision":
                return row.RegionCode.Length >= 2 ? $"QĐ-{row.RegionCode[..2]}/2020" : "QĐ-2020";
            case "ClassificationId": return context.ClassificationCode ?? string.Empty;
            case "VillageTypeId": return context.VillageTypeCode ?? string.Empty;
            case "IndustryGroupId": return context.IndustryGroupCode ?? string.Empty;
            case "OutputUnitId":
                if (context.OutputUnitId.HasValue) return context.OutputUnitId.Value;
                return string.Empty;
            case "ExportCategoryId":
                if (context.ExportCategoryId.HasValue) return context.ExportCategoryId.Value;
                return string.Empty;
            case "ReportPeriod": return row.ReportPeriod;
            case "PeriodType": return context.IsMonthly ? 4 : 1;
            case "Status": return 1;
            case "HouseholdCount": return 120 + rowIndex * 35;
            case "EnterpriseCount": return 5 + rowIndex * 3;
            case "TotalLabor": return 300 + rowIndex * 60;
            case "ArtisanCount": return 3 + rowIndex;
            case "ActiveMonths": return 12;
            case "Revenue": return 1_200_000_000m + rowIndex * 150_000_000m;
            case "Output": return 50_000m + rowIndex * 10_000m;
            case "ProductionArea": return 15_000m + rowIndex * 2_000m;
            case "AvgIncome": return 6_500_000m + rowIndex * 500_000m;
            case "SupportFunding": return 100_000_000m;
            case "DigitalLevel": return 2;
            case "GrowthRate": return 5 + rowIndex;
            case "ExportRate": return 20m;
            case "ImportMaterialRate": return 10m;
            case "TrainedLaborRate": return 40m;
            case "ProductionProcess": return "Truyền thống";
            case "TrainingNeed": return "Đào tạo kỹ năng sản xuất theo hướng hiện đại";
        }

        return dataType switch
        {
            "int" or "integer" or "long" or "int32" or "int64" => 0,
            "bool" or "boolean" => false,
            "datetime" or "date" => "2020-01-15",
            "decimal" or "double" or "float" or "number" => 0m,
            _ => string.Empty,
        };
    }

    private sealed record TemplateSampleRow(
        string VillageCode,
        string Name,
        string RegionCode,
        string Address,
        string ReportPeriod);

    private sealed record SampleContext(
        bool IsMonthly,
        IReadOnlyList<TemplateSampleRow> Rows,
        string? ClassificationCode,
        string? VillageTypeCode,
        string? IndustryGroupCode,
        int? OutputUnitId,
        int? ExportCategoryId);
}

