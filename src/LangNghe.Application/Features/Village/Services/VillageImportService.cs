using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using LangNghe.Application.Features.Import.Constants;
using LangNghe.Application.Features.Village.Dtos;
using LangNghe.Application.Features.Village.Interfaces;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using RegionEntity = LangNghe.Domain.Entities.Region;

namespace LangNghe.Application.Features.Village.Services;

/// <summary>Đọc, xác thực và import danh sách Làng nghề từ file Excel dslangnghe.xlsx.</summary>
public class VillageImportService : IVillageImportService
{
    private const string SheetName = "Tong_LangNghe_Nghe";
    private const string TemplateCode = "DSLANGNGHE";

    private readonly ILangNgheDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IVillageOwnershipService _ownershipService;
    private readonly IVillageIdentifierGenerator _identifierCodeService;

    public VillageImportService(
        ILangNgheDbContext context,
        ICurrentUserService currentUser,
        IVillageOwnershipService ownershipService,
        IVillageIdentifierGenerator identifierCodeService)
        => (_context, _currentUser, _ownershipService, _identifierCodeService) = (context, currentUser, ownershipService, identifierCodeService);

    public async Task<VillageImportPreviewDto> PreviewAsync(Stream stream, string importMode, CancellationToken cancellationToken)
    {
        ValidateMode(importMode);
        var rows = ReadRows(stream);
        var validation = await ValidateRowsAsync(rows, importMode, cancellationToken);
        return new VillageImportPreviewDto(
            validation.Count,
            validation.Count(x => x.IsValid),
            validation.Count(x => !x.IsValid),
            validation.Select(x => x.Preview).ToList());
    }

    public async Task<VillageImportResultDto> ImportAsync(Stream stream, string fileName, long fileSizeBytes, string importMode, CancellationToken cancellationToken)
    {
        ValidateMode(importMode);
        var parsedRows = ReadRows(stream);
        var validation = await ValidateRowsAsync(parsedRows, importMode, cancellationToken);
        var errors = validation.Where(x => !x.IsValid)
            .Select(x => new VillageImportErrorDto(x.Row.RowNumber, x.Row.VillageCode, string.Join("; ", x.Errors)))
            .ToList();

        if (validation.Count == 0)
            throw new BusinessException("File không có dữ liệu làng nghề");
        if (errors.Count > validation.Count * 0.1)
            throw new BusinessException($"Vượt ngưỡng lỗi 10% ({errors.Count}/{validation.Count} dòng lỗi) — không import để đảm bảo an toàn");

        var validRows = validation.Where(x => x.IsValid).ToList();
        var codes = validRows.Select(x => x.Row.VillageCode!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var existing = await _context.CraftVillages.AsTracking()
            .Where(x => codes.Contains(x.VillageCode))
            .ToListAsync(cancellationToken);
        var existingByCode = existing.ToDictionary(x => x.VillageCode, StringComparer.OrdinalIgnoreCase);

        var now = DateTime.UtcNow;
        var batchId = Guid.NewGuid();
        var history = new ImportHistory
        {
            Id = batchId,
            FileName = fileName,
            FileSizeBytes = fileSizeBytes,
            TemplateCode = TemplateCode,
            ImportMode = importMode,
            UploadedBy = _currentUser.UserId ?? 0,
            UploadedByRegionId = _currentUser.RegionId,
            TotalRows = validation.Count,
            ErrorRows = errors.Count,
            SuccessRows = validRows.Count,
            WarningRows = 0,
            Status = ImportStatus.Completed,
            StartedAt = now,
            CompletedAt = now,
            ErrorSummary = errors.Count == 0 ? null : string.Join(" | ", errors.Select(x => $"Dòng {x.RowNumber}: {x.Message}"))
        };
        _context.ImportHistories.Add(history);

        foreach (var error in errors)
        {
            _context.ImportErrorLogs.Add(new ImportErrorLog
            {
                ImportBatchId = batchId,
                RowNumber = error.RowNumber,
                ErrorCode = "VILLAGE_IMPORT_VALIDATION",
                ErrorMessage = error.Message,
                RawValue = error.VillageCode,
                Severity = 1,
                CreatedAt = now
            });
        }

        var importedRows = 0;
        var updatedRows = 0;
        foreach (var item in validRows)
        {
            var row = item.Row;
            var code = row.VillageCode!.Trim();
            var isNew = !existingByCode.TryGetValue(code, out var village);
            var identifierComboChanged = false;

            if (isNew)
            {
                village = new CraftVillage
                {
                    VillageCode = code,
                    Name = row.Name!.Trim(),
                    Status = 0,
                    IsPublished = false,
                    CreatedAt = now,
                    CreatedBy = _currentUser.UserId
                };
                _context.CraftVillages.Add(village);
                existingByCode[code] = village;
                importedRows++;
            }
            else
            {
                // Kiểm tra quyền trên làng nghề nguồn (Update đổi làng/địa bàn phải check cả nguồn lẫn đích).
                await _ownershipService.ValidateVillageAccessAsync(village!.Id, cancellationToken);
                identifierComboChanged = village.RegionId != item.RegionId!.Value || village.IndustryGroupId != item.IndustryGroupId;
                village.UpdatedAt = now;
                village.UpdatedBy = _currentUser.UserId;
                updatedRows++;
            }

            village.Name = row.Name!.Trim();
            village.RegionId = item.RegionId!.Value;
            village.Address = NullIfEmpty(row.Address);
            village.RecognitionDecision = NullIfEmpty(row.Decision);
            village.RecognitionDate = item.RecognitionDate;
            village.ClassificationId = item.ClassificationId;
            village.VillageTypeId = item.VillageTypeId;
            village.IndustryGroupId = item.IndustryGroupId;
            village.NeedRestoration = item.NeedRestoration;
            village.Status = item.Status;

            if (isNew || identifierComboChanged)
            {
                village.IdentifierCode = await _identifierCodeService.GenerateAsync(
                    village.RegionId,
                    village.IndustryGroupId,
                    isNew ? null : village.Id,
                    cancellationToken);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return new VillageImportResultDto(validation.Count, importedRows, updatedRows, errors.Count, errors);
    }

    /// <summary>
    /// Sinh file Excel mẫu theo cấu trúc dslangnghe.xlsx:
    /// sheet Tong_LangNghe_Nghe (title dòng 1, header dòng 2) + sheet Tra cuu xa lọc theo DataScope.
    /// </summary>
    public async Task<byte[]> CreateTemplateAsync(CancellationToken cancellationToken)
    {
        var scope = ResolveOperatorScope();
        var userRegionId = _currentUser.RegionId;
        if (scope != 1 && !userRegionId.HasValue)
            throw new BusinessException("Tài khoản chưa được gán địa bàn (RegionId) nên không thể sinh file mẫu");

        var regions = await _context.Regions.AsNoTracking().Where(x => x.IsActive).ToListAsync(cancellationToken);
        var provinces = regions.Where(x => x.LevelType == 1).ToList();
        var communes = regions.Where(x => x.LevelType == 2).ToList();

        List<RegionEntity> lookupCommunes;
        if (scope == 1)
            lookupCommunes = communes.OrderBy(x => x.RegionCode).Take(30).ToList();
        else if (scope == 2)
            lookupCommunes = communes.Where(x => x.ParentId == userRegionId).OrderBy(x => x.RegionCode).ToList();
        else
            lookupCommunes = communes.Where(x => x.Id == userRegionId).ToList();

        if (lookupCommunes.Count == 0)
            throw new BusinessException("Không tìm thấy xã/phường nào trong phạm vi quản lý để sinh file mẫu");

        var sampleCommunes = lookupCommunes.Take(3).ToList();
        var provinceById = provinces.ToDictionary(x => x.Id);

        var classification = (await _context.Classifications.AsNoTracking().OrderBy(x => x.Id).Take(1).ToListAsync(cancellationToken)).FirstOrDefault();
        var villageTypes = await _context.VillageTypes.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Id).ToListAsync(cancellationToken);
        var villageType = villageTypes.FirstOrDefault(x => string.Equals(x.Code, "LNTT", StringComparison.OrdinalIgnoreCase))
            ?? villageTypes.FirstOrDefault();
        var industryGroup = (await _context.IndustryGroups.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Id).Take(1).ToListAsync(cancellationToken)).FirstOrDefault();

        using var workbook = CreateWorkbook();
        var ws = workbook.Worksheets.Add(SheetName);

        // Title dòng 1, header dòng 2 (khớp quy tắc tự dò header của parser).
        ws.Cell(1, 1).Value = "DANH SÁCH LÀNG NGHỀ (TEMPLATE IMPORT)";
        ws.Range(1, 1, 1, 16).Merge();
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        string[] headers =
        [
            "STT", "Ma lang nghe", "Ten lang nghe", "MaTinh", "TinhThanh", "Ma xa", "Ten xa",
            "DFDS", "Quyet dinh", "Phan loai", "Loai hinh", "Nhom nganh", "Dia chi",
            "Can phuc hoi", "Trang thai", "Ghi chú"
        ];
        for (var i = 0; i < headers.Length; i++)
            ws.Cell(2, i + 1).Value = headers[i];
        StyleHeader(ws, 2, headers.Length);

        // Cột "Ma lang nghe" (2) và "Ma xa" (6) giữ dạng Text để không mất số 0 đầu.
        ws.Column(2).Style.NumberFormat.Format = "@";
        ws.Column(6).Style.NumberFormat.Format = "@";

        var rowIdx = 3;
        var stt = 1;
        foreach (var commune in sampleCommunes)
        {
            var province = provinceById.GetValueOrDefault(commune.ParentId ?? 0);
            var provinceCode = province?.RegionCode ?? "99";
            var villageCode = $"{provinceCode}99{stt:00}";

            ws.Cell(rowIdx, 1).Value = stt;
            ws.Cell(rowIdx, 2).Value = villageCode;
            ws.Cell(rowIdx, 3).Value = $"Làng nghề mẫu {stt}";
            ws.Cell(rowIdx, 4).Value = provinceCode;
            ws.Cell(rowIdx, 5).Value = province?.Name ?? string.Empty;
            ws.Cell(rowIdx, 6).Value = commune.RegionCode;
            ws.Cell(rowIdx, 7).Value = commune.Name;
            ws.Cell(rowIdx, 8).Value = $"{DateTime.UtcNow.Year - 1}-01-15";
            ws.Cell(rowIdx, 9).Value = "000/QĐ-UBND";
            ws.Cell(rowIdx, 10).Value = classification?.Id ?? 1;
            ws.Cell(rowIdx, 11).Value = villageType?.Code ?? "LN";
            ws.Cell(rowIdx, 12).Value = industryGroup?.Id ?? 1;
            ws.Cell(rowIdx, 13).Value = $"Địa chỉ mẫu {stt}";
            ws.Cell(rowIdx, 14).Value = "FALSE";
            ws.Cell(rowIdx, 15).Value = 0;
            ws.Cell(rowIdx, 16).Value = string.Empty;
            rowIdx++;
            stt++;
        }

        ws.Columns().AdjustToContents();
        ws.Column(3).Width = Math.Max(ws.Column(3).Width, 30);

        // Sheet tra cứu xã lọc theo DataScope của user hiện tại.
        var lookup = workbook.Worksheets.Add("Tra cuu xa");
        string[] lookupHeaders = ["Ma xa", "Ten xa", "MaTinh", "TinhThanh"];
        for (var i = 0; i < lookupHeaders.Length; i++)
            lookup.Cell(1, i + 1).Value = lookupHeaders[i];
        StyleHeader(lookup, 1, lookupHeaders.Length);
        lookup.Column(1).Style.NumberFormat.Format = "@";
        lookup.Column(3).Style.NumberFormat.Format = "@";

        var lrow = 2;
        foreach (var commune in lookupCommunes)
        {
            var province = provinceById.GetValueOrDefault(commune.ParentId ?? 0);
            lookup.Cell(lrow, 1).Value = commune.RegionCode;
            lookup.Cell(lrow, 2).Value = commune.Name;
            lookup.Cell(lrow, 3).Value = province?.RegionCode ?? string.Empty;
            lookup.Cell(lrow, 4).Value = province?.Name ?? string.Empty;
            lrow++;
        }
        lookup.Columns().AdjustToContents();
        lookup.Column(2).Width = Math.Max(lookup.Column(2).Width, 30);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private async Task<List<ValidatedRow>> ValidateRowsAsync(List<RawRow> rows, string importMode, CancellationToken cancellationToken)
    {
        var scope = ResolveOperatorScope();
        var userRegionId = _currentUser.RegionId;
        if (scope != 1 && !userRegionId.HasValue)
            throw new BusinessException("Tài khoản chưa được gán địa bàn (RegionId) nên không thể import làng nghề");

        var codes = rows.Select(x => x.VillageCode?.Trim()).Where(x => !string.IsNullOrEmpty(x)).ToList();
        var existingVillages = await _context.CraftVillages.AsNoTracking()
            .Where(x => codes.Contains(x.VillageCode))
            .Select(x => new { x.Id, x.VillageCode })
            .ToListAsync(cancellationToken);
        var existingByCode = existingVillages.ToDictionary(x => x.VillageCode, StringComparer.OrdinalIgnoreCase);

        var regionRows = await _context.Regions.AsNoTracking().Where(x => x.IsActive)
            .Select(x => new { x.Id, x.RegionCode, x.ParentId, x.LevelType })
            .ToListAsync(cancellationToken);
        var regionById = regionRows.ToDictionary(x => x.Id);
        var communeByCode = regionRows.Where(x => x.LevelType == 2).ToDictionary(x => x.RegionCode, x => x.Id, StringComparer.OrdinalIgnoreCase);

        var classRows = await _context.Classifications.AsNoTracking().ToListAsync(cancellationToken);
        var classById = classRows.ToDictionary(x => x.Id);
        var classByCode = classRows.ToDictionary(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase);

        var typeRows = await _context.VillageTypes.AsNoTracking().Where(x => x.IsActive).ToListAsync(cancellationToken);
        var typeById = typeRows.ToDictionary(x => x.Id);
        var typeByCode = typeRows.ToDictionary(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase);

        var groupRows = await _context.IndustryGroups.AsNoTracking().Where(x => x.IsActive).ToListAsync(cancellationToken);
        var groupById = groupRows.ToDictionary(x => x.Id);
        var groupByCode = groupRows.ToDictionary(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<ValidatedRow>();

        foreach (var row in rows)
        {
            var errors = new List<string>();
            var villageCode = NullIfEmpty(row.VillageCode);
            var name = NullIfEmpty(row.Name);
            int? regionId = null;
            int? classificationId = null;
            int? villageTypeId = null;
            int? industryGroupId = null;
            DateTime? recognitionDate = null;
            var needRestoration = false;
            byte status = 0;

            if (villageCode == null)
                errors.Add("Ma lang nghe là bắt buộc");
            else if (!Regex.IsMatch(villageCode, @"^\d{5,10}$"))
                errors.Add("Ma lang nghe phải có từ 5 đến 10 chữ số");
            else if (!seen.Add(villageCode))
                errors.Add("Ma lang nghe bị trùng trong file");

            if (name == null)
                errors.Add("Ten lang nghe là bắt buộc");

            var regionRaw = NullIfEmpty(row.Region);
            if (regionRaw == null)
            {
                errors.Add("Ma xa là bắt buộc");
            }
            else if (communeByCode.TryGetValue(regionRaw, out var regionIdByCode))
            {
                regionId = regionIdByCode;
            }
            else if (int.TryParse(regionRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var regionIdNum) && regionById.ContainsKey(regionIdNum))
            {
                var region = regionById[regionIdNum];
                if (region.LevelType != 2) errors.Add("Ma xa phải là cấp Xã/Phường");
                else regionId = regionIdNum;
            }
            else
            {
                errors.Add($"Ma xa không tồn tại: {regionRaw}");
            }

            var classRaw = NullIfEmpty(row.Classification);
            if (classRaw == null)
                errors.Add("Phan loai là bắt buộc");
            else if (int.TryParse(classRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var classIdNum) && classById.ContainsKey(classIdNum))
                classificationId = classIdNum;
            else if (classByCode.TryGetValue(classRaw, out var classIdByCode))
                classificationId = classIdByCode;
            else
                errors.Add($"Phan loai không hợp lệ: {classRaw}");

            var typeRaw = NullIfEmpty(row.VillageType);
            if (typeRaw == null)
            {
                // Loai hinh cho phép null khi Phan loai = 2 (Nghề).
                if (classificationId != 2)
                    errors.Add("Loai hinh là bắt buộc khi Phan loai khác 2 (Nghề)");
            }
            else if (int.TryParse(typeRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var typeIdNum) && typeById.ContainsKey(typeIdNum))
                villageTypeId = typeIdNum;
            else if (typeByCode.TryGetValue(typeRaw, out var typeIdByCode))
                villageTypeId = typeIdByCode;
            else if (typeRaw.Equals("LN", StringComparison.OrdinalIgnoreCase) && typeByCode.TryGetValue("LNTT", out var lnttId))
                villageTypeId = lnttId;
            else
                errors.Add($"Loai hinh không hợp lệ: {typeRaw}");

            var groupRaw = NullIfEmpty(row.IndustryGroup);
            if (groupRaw == null)
                errors.Add("Nhom nganh là bắt buộc");
            else if (int.TryParse(groupRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var groupIdNum) && groupById.ContainsKey(groupIdNum))
                industryGroupId = groupIdNum;
            else if (groupByCode.TryGetValue(groupRaw, out var groupIdByCode))
                industryGroupId = groupIdByCode;
            else
                errors.Add($"Nhom nganh không hợp lệ: {groupRaw}");

            if (row.Date == null)
            {
                errors.Add("DFDS (Ngày công nhận) là bắt buộc");
            }
            else
            {
                recognitionDate = ParseRecognitionDate(row.Date);
                if (recognitionDate == null)
                    errors.Add($"DFDS (Ngày công nhận) không đúng định dạng (yyyy-M-d, yyyy-MM-dd hoặc yyyy): {row.Date}");
            }

            var needRaw = NullIfEmpty(row.NeedRestoration);
            if (needRaw != null && !TryParseBool(needRaw, out needRestoration))
                errors.Add($"Can phuc hoi không hợp lệ (TRUE/FALSE): {row.NeedRestoration}");

            var statusRaw = NullIfEmpty(row.Status);
            if (statusRaw != null)
            {
                if (byte.TryParse(statusRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var statusVal) && statusVal <= 3)
                    status = statusVal;
                else
                    errors.Add($"Trang thai không hợp lệ (0/1/2): {row.Status}");
            }

            var exists = villageCode != null && existingByCode.ContainsKey(villageCode);
            if (importMode == ImportMode.INSERT_ONLY && exists)
                errors.Add("Ma lang nghe đã tồn tại");
            if (importMode == ImportMode.UPDATE_ONLY && !exists)
                errors.Add("Ma lang nghe chưa tồn tại");

            if (scope != 1 && regionId.HasValue && villageCode is { Length: >= 2 })
            {
                var region = regionById[regionId.Value];
                var provinceCode = villageCode.Substring(0, 2);
                if (scope == 2)
                {
                    var province = regionRows.FirstOrDefault(r => r.Id == userRegionId && r.LevelType == 1);
                    if (province == null)
                        errors.Add("Không xác định được tỉnh của tài khoản");
                    else
                    {
                        if (!string.Equals(province.RegionCode, provinceCode, StringComparison.OrdinalIgnoreCase))
                            errors.Add($"2 số đầu mã LN phải khớp mã tỉnh ({province.RegionCode})");
                        if (region.ParentId != userRegionId)
                            errors.Add("Xã không thuộc tỉnh mình quản lý");
                    }
                }
                else
                {
                    if (regionId.Value != userRegionId)
                        errors.Add("Làng nghề phải thuộc xã mình quản lý");
                    else
                    {
                        var myProvince = regionRows.FirstOrDefault(r => r.Id == region.ParentId && r.LevelType == 1);
                        if (myProvince == null)
                            errors.Add("Xã không thuộc tỉnh nào");
                        else if (!string.Equals(myProvince.RegionCode, provinceCode, StringComparison.OrdinalIgnoreCase))
                            errors.Add($"2 số đầu mã LN phải khớp mã tỉnh ({myProvince.RegionCode})");
                    }
                }
            }

            var preview = new VillageImportRowDto(
                row.RowNumber,
                villageCode,
                name,
                regionId,
                regionId.HasValue ? regionById[regionId.Value].RegionCode : null,
                classificationId,
                villageTypeId,
                industryGroupId,
                recognitionDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                NullIfEmpty(row.Decision),
                NullIfEmpty(row.Address),
                needRestoration,
                status,
                errors.Count == 0,
                errors);
            result.Add(new ValidatedRow(row, regionId, classificationId, villageTypeId, industryGroupId, recognitionDate, needRestoration, status, errors, preview));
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

        // Tự dò dòng header chứa "Ma lang nghe" (hỗ trợ dòng 1 và dòng 2).
        var headerRow = 0;
        for (var r = 1; r <= 2; r++)
        {
            for (var c = 1; c <= lastCol; c++)
            {
                if (string.Equals(sheet.Cell(r, c).GetString()?.Trim(), "Ma lang nghe", StringComparison.OrdinalIgnoreCase))
                {
                    headerRow = r;
                    break;
                }
            }

            if (headerRow != 0) break;
        }

        if (headerRow == 0)
            throw new BusinessException("Không tìm thấy dòng header chứa 'Ma lang nghe' (hỗ trợ dòng 1 hoặc dòng 2)");

        var cols = BuildColumnMap(sheet, headerRow, lastCol);

        var rows = new List<RawRow>();
        for (var r = headerRow + 1; r <= lastRow; r++)
        {
            var row = sheet.Row(r);
            var values = new[]
            {
                GetText(row, cols, "VillageCode"),
                GetText(row, cols, "Name"),
                GetText(row, cols, "Region"),
                GetDateText(row, cols, "Date"),
                GetText(row, cols, "Decision"),
                GetText(row, cols, "Classification"),
                GetText(row, cols, "VillageType"),
                GetText(row, cols, "IndustryGroup"),
                GetText(row, cols, "Address"),
                GetText(row, cols, "NeedRestoration"),
                GetText(row, cols, "Status"),
            };
            if (values.All(string.IsNullOrWhiteSpace)) continue;
            rows.Add(new RawRow(r, values[0], values[1], values[2], values[3], values[4], values[5], values[6], values[7], values[8], values[9], values[10]));
        }

        return rows;
    }

    private static Dictionary<string, int> BuildColumnMap(IXLWorksheet sheet, int headerRow, int lastCol)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var c = 1; c <= lastCol; c++)
        {
            var header = sheet.Cell(headerRow, c).GetString()?.Trim();
            if (string.IsNullOrEmpty(header)) continue;

            if (header.Equals("DFDS", StringComparison.OrdinalIgnoreCase))
                map["Date"] = c;
            else if (header.Equals("Ngay cong nhan", StringComparison.OrdinalIgnoreCase))
                map.TryAdd("Date", c);
            else if (header.Equals("Ma lang nghe", StringComparison.OrdinalIgnoreCase))
                map.TryAdd("VillageCode", c);
            else if (header.Equals("Ten lang nghe", StringComparison.OrdinalIgnoreCase))
                map.TryAdd("Name", c);
            else if (header.Equals("Ma xa", StringComparison.OrdinalIgnoreCase))
                map.TryAdd("Region", c);
            else if (header.Equals("Quyet dinh", StringComparison.OrdinalIgnoreCase))
                map.TryAdd("Decision", c);
            else if (header.Equals("Phan loai", StringComparison.OrdinalIgnoreCase))
                map.TryAdd("Classification", c);
            else if (header.Equals("Loai hinh", StringComparison.OrdinalIgnoreCase))
                map.TryAdd("VillageType", c);
            else if (header.Equals("Nhom nganh", StringComparison.OrdinalIgnoreCase))
                map.TryAdd("IndustryGroup", c);
            else if (header.Equals("Dia chi", StringComparison.OrdinalIgnoreCase))
                map.TryAdd("Address", c);
            else if (header.Equals("Can phuc hoi", StringComparison.OrdinalIgnoreCase))
                map.TryAdd("NeedRestoration", c);
            else if (header.Equals("Trang thai", StringComparison.OrdinalIgnoreCase))
                map.TryAdd("Status", c);
        }

        return map;
    }

    private static string? GetText(IXLRow row, Dictionary<string, int> cols, string field)
        => cols.TryGetValue(field, out var c) ? NullIfEmpty(row.Cell(c).GetString()) : null;

    private static string? GetDateText(IXLRow row, Dictionary<string, int> cols, string field)
    {
        if (!cols.TryGetValue(field, out var c)) return null;
        var cell = row.Cell(c);
        if (cell.IsEmpty()) return null;
        if (cell.DataType == XLDataType.DateTime)
            return cell.GetDateTime().ToString("yyyy-M-d", CultureInfo.InvariantCulture);
        return NullIfEmpty(cell.GetString());
    }

    private static DateTime? ParseRecognitionDate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();
        var formats = new[] { "yyyy-M-d", "yyyy-MM-dd", "yyyy" };
        if (DateTime.TryParseExact(text, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return dt.Date;
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var year) && year is >= 1900 and <= 2100)
            return new DateTime(year, 1, 1);
        return null;
    }

    private static bool TryParseBool(string text, out bool value)
    {
        if (bool.TryParse(text, out value)) return true;
        if (text == "1") { value = true; return true; }
        if (text == "0") { value = false; return true; }
        if (text.Equals("Có", StringComparison.OrdinalIgnoreCase) || text.Equals("Co", StringComparison.OrdinalIgnoreCase)) { value = true; return true; }
        if (text.Equals("Không", StringComparison.OrdinalIgnoreCase) || text.Equals("Khong", StringComparison.OrdinalIgnoreCase)) { value = false; return true; }
        value = false;
        return false;
    }

    private static void ValidateMode(string importMode)
    {
        if (importMode != ImportMode.INSERT_ONLY && importMode != ImportMode.UPDATE_ONLY && importMode != ImportMode.UPSERT)
            throw new BusinessException("Import mode không hợp lệ");
    }

    /// <summary>Đọc DataScope của người thao tác, chặn fail-closed khi thiếu/không hợp lệ.</summary>
    private int ResolveOperatorScope()
    {
        var dataScope = _currentUser.DataScope;
        if (dataScope is null)
            throw new BusinessException("Không xác định được phạm vi dữ liệu (DataScope) của tài khoản đang đăng nhập");
        if (dataScope is not (1 or 2 or 3))
            throw new BusinessException("Phạm vi dữ liệu (DataScope) không hợp lệ");
        return dataScope.Value;
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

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

    private sealed record RawRow(
        int RowNumber,
        string? VillageCode,
        string? Name,
        string? Region,
        string? Date,
        string? Decision,
        string? Classification,
        string? VillageType,
        string? IndustryGroup,
        string? Address,
        string? NeedRestoration,
        string? Status);

    private sealed record ValidatedRow(
        RawRow Row,
        int? RegionId,
        int? ClassificationId,
        int? VillageTypeId,
        int? IndustryGroupId,
        DateTime? RecognitionDate,
        bool NeedRestoration,
        byte Status,
        List<string> Errors,
        VillageImportRowDto Preview)
    {
        public bool IsValid => Errors.Count == 0;
    }
}
