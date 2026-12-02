using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ClosedXML.Excel;
using LangNghe.Application.Common;
using LangNghe.Application.Features.Village.Dtos;
using LangNghe.Application.Features.Village.Interfaces;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Application.Features.Village.Services;

/// <summary>
/// Xuất báo cáo Excel cho module Làng nghề (dùng ClosedXML).
/// Dữ liệu chỉ lấy từ bảng CraftVillage — KHÔNG liên quan bảng PeriodicMetric.
/// </summary>
public class VillageExportService : IVillageExportService
{
    private readonly ILangNgheDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public VillageExportService(ILangNgheDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    /// <summary>
    /// Áp dụng DataScope + toàn bộ điều kiện lọc giống hệt GetVillageListQuery
    /// để báo cáo khớp với danh sách đang hiển thị trên màn hình.
    /// </summary>
    private IQueryable<CraftVillage> BuildFilteredQuery(VillageFilterDto filter)
    {
        var query = _context.CraftVillages.AsNoTracking().AsQueryable()
            .ApplyDataScopeFilter(_currentUserService);

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            query = query.Where(v => v.Name.Contains(filter.Keyword) || v.VillageCode.Contains(filter.Keyword));
        }

        if (filter.ProvinceId.HasValue)
        {
            query = query.Where(v => v.Region != null && v.Region.ParentId == filter.ProvinceId);
        }

        if (filter.CommuneId.HasValue)
        {
            query = query.Where(v => v.RegionId == filter.CommuneId);
        }

        if (filter.VillageTypeId.HasValue)
        {
            query = query.Where(v => v.VillageTypeId == filter.VillageTypeId);
        }

        if (filter.IndustryGroupId.HasValue)
        {
            query = query.Where(v => v.IndustryGroupId == filter.IndustryGroupId);
        }

        if (filter.ClassificationId.HasValue)
        {
            query = query.Where(v => v.ClassificationId == filter.ClassificationId);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(v => v.Status == filter.Status);
        }

        if (filter.IsPublished.HasValue)
        {
            query = query.Where(v => v.IsPublished == filter.IsPublished);
        }

        return query;
    }

    /// <summary>
    /// Tạo workbook với metadata thời gian chuẩn (tránh lỗi ClosedXML — bài học số 12).
    /// </summary>
    private static XLWorkbook CreateWorkbook()
    {
        var workbook = new XLWorkbook();
        var fixedDate = new DateTime(2026, 1, 1);
        workbook.Properties.Created = fixedDate;
        workbook.Properties.Modified = fixedDate;
        return workbook;
    }

    /// <summary>Định dạng dòng tiêu đề: in đậm, nền xám, viền, canh giữa.</summary>
    private static void StyleHeader(IXLWorksheet ws, int headerRow, int columnCount)
    {
        var headerRange = ws.Range(headerRow, 1, headerRow, columnCount);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
    }

    /// <summary>Định dạng dòng TỔNG CỘNG: in đậm, nền vàng nhạt.</summary>
    private static void StyleTotalRow(IXLWorksheet ws, int row, int columnCount)
    {
        var range = ws.Range(row, 1, row, columnCount);
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF2CC");
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
    }

    public async Task<byte[]> ExportSummaryByProvinceAsync(VillageFilterDto filter, CancellationToken ct)
    {
        // Lấy dữ liệu làng nghề kèm thông tin Tỉnh (Region.Parent) và Loại hình (để biết LNTT).
        var rows = await BuildFilteredQuery(filter)
            .Select(v => new
            {
                ProvinceName = v.Region != null && v.Region.Parent != null ? v.Region.Parent.Name : "Chưa xác định",
                IsTraditional = v.VillageType != null && v.VillageType.IsTraditional
            })
            .ToListAsync(ct);

        // Group theo Tỉnh: tổng số LN, số LNTT.
        var grouped = rows
            .GroupBy(r => r.ProvinceName)
            .Select(g => new
            {
                ProvinceName = g.Key,
                Total = g.Count(),
                NonTraditional = g.Count(x => !x.IsTraditional),
                Traditional = g.Count(x => x.IsTraditional)
            })
            .OrderBy(g => g.ProvinceName)
            .ToList();

        using var workbook = CreateWorkbook();
        var ws = workbook.Worksheets.Add("tinhthanh");

        ws.Cell(1, 1).Value = "BÁO CÁO TỔNG HỢP LÀNG NGHỀ THEO TỈNH/THÀNH PHỐ";
        ws.Range(1, 1, 1, 5).Merge();
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        const int headerRow = 3;
        ws.Cell(headerRow, 1).Value = "STT";
        ws.Cell(headerRow, 2).Value = "TÊN ĐỊA PHƯƠNG";
        ws.Cell(headerRow, 3).Value = "Tổng số LN, LNTT";
        ws.Cell(headerRow, 4).Value = "Làng nghề";
        ws.Cell(headerRow, 5).Value = "Làng nghề TT";
        StyleHeader(ws, headerRow, 5);

        int rowIdx = headerRow + 1;
        int stt = 1;
        int totalAll = 0;
        int totalNonTraditional = 0;
        int totalTraditional = 0;

        foreach (var g in grouped)
        {
            ws.Cell(rowIdx, 1).Value = stt++;
            ws.Cell(rowIdx, 2).Value = g.ProvinceName;
            ws.Cell(rowIdx, 3).Value = g.Total;
            ws.Cell(rowIdx, 4).Value = g.NonTraditional;
            ws.Cell(rowIdx, 5).Value = g.Traditional;
            totalAll += g.Total;
            totalNonTraditional += g.NonTraditional;
            totalTraditional += g.Traditional;
            rowIdx++;
        }

        // Dòng TỔNG CỘNG.
        ws.Cell(rowIdx, 1).Value = "";
        ws.Cell(rowIdx, 2).Value = "TỔNG CỘNG";
        ws.Cell(rowIdx, 3).Value = totalAll;
        ws.Cell(rowIdx, 4).Value = totalNonTraditional;
        ws.Cell(rowIdx, 5).Value = totalTraditional;
        StyleTotalRow(ws, rowIdx, 5);

        ws.Columns().AdjustToContents();
        ws.Column(2).Width = Math.Max(ws.Column(2).Width, 30);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<byte[]> ExportDetailedAsync(VillageFilterDto filter, CancellationToken ct)
    {
        var rows = await BuildFilteredQuery(filter)
            .OrderBy(v => v.Region != null && v.Region.Parent != null ? v.Region.Parent.Name : string.Empty)
            .ThenBy(v => v.Name)
            .Select(v => new
            {
                ProvinceName = v.Region != null && v.Region.Parent != null ? v.Region.Parent.Name : null,
                VillageName = v.Name,
                CommuneName = v.Region != null ? v.Region.Name : null,
                IsTraditional = v.VillageType != null && v.VillageType.IsTraditional,
                VillageTypeName = v.VillageType != null ? v.VillageType.Name : null,
                IndustryGroupName = v.IndustryGroup != null ? v.IndustryGroup.Name : null,
                RecognitionYear = v.RecognitionDate != null ? v.RecognitionDate.Value.Year : (int?)null
            })
            .ToListAsync(ct);

        using var workbook = CreateWorkbook();
        var ws = workbook.Worksheets.Add("TH-LN-LNTT");

        ws.Cell(1, 1).Value = "BÁO CÁO CHI TIẾT DANH SÁCH LÀNG NGHỀ";
        ws.Range(1, 1, 1, 7).Merge();
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        const int headerRow = 3;
        ws.Cell(headerRow, 1).Value = "STT";
        ws.Cell(headerRow, 2).Value = "Tỉnh/TP";
        ws.Cell(headerRow, 3).Value = "Tên làng nghề";
        ws.Cell(headerRow, 4).Value = "Địa chỉ (Xã/Phường)";
        ws.Cell(headerRow, 5).Value = "Loại hình (LN/LNTT)";
        ws.Cell(headerRow, 6).Value = "Nhóm ngành nghề";
        ws.Cell(headerRow, 7).Value = "Năm công nhận";
        StyleHeader(ws, headerRow, 7);

        int rowIdx = headerRow + 1;
        int stt = 1;

        foreach (var r in rows)
        {
            ws.Cell(rowIdx, 1).Value = stt++;
            ws.Cell(rowIdx, 2).Value = r.ProvinceName ?? "-";
            ws.Cell(rowIdx, 3).Value = r.VillageName;
            ws.Cell(rowIdx, 4).Value = r.CommuneName ?? "-";
            ws.Cell(rowIdx, 5).Value = r.IsTraditional ? "LNTT" : "LN";
            ws.Cell(rowIdx, 6).Value = r.IndustryGroupName ?? "-";
            if (r.RecognitionYear.HasValue)
                ws.Cell(rowIdx, 7).Value = r.RecognitionYear.Value;
            else
                ws.Cell(rowIdx, 7).Value = "-";
            rowIdx++;
        }

        ws.Columns().AdjustToContents();
        ws.Column(3).Width = Math.Max(ws.Column(3).Width, 35);
        ws.Column(4).Width = Math.Max(ws.Column(4).Width, 25);
        ws.Column(6).Width = Math.Max(ws.Column(6).Width, 25);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<byte[]> ExportSummaryTraditionalAsync(VillageFilterDto filter, CancellationToken ct)
    {
        // Chỉ lấy làng nghề truyền thống (VillageType.IsTraditional == true), group theo Nhóm ngành nghề.
        var rows = await BuildFilteredQuery(filter)
            .Where(v => v.VillageType != null && v.VillageType.IsTraditional)
            .Select(v => new
            {
                IndustryGroupName = v.IndustryGroup != null ? v.IndustryGroup.Name : "Chưa phân nhóm"
            })
            .ToListAsync(ct);

        var grouped = rows
            .GroupBy(r => r.IndustryGroupName)
            .Select(g => new
            {
                IndustryGroupName = g.Key,
                Count = g.Count()
            })
            .OrderByDescending(g => g.Count)
            .ThenBy(g => g.IndustryGroupName)
            .ToList();

        using var workbook = CreateWorkbook();
        var ws = workbook.Worksheets.Add("TH-NgheTT");

        ws.Cell(1, 1).Value = "BÁO CÁO TỔNG HỢP NGHỀ TRUYỀN THỐNG THEO NHÓM NGÀNH NGHỀ";
        ws.Range(1, 1, 1, 3).Merge();
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        const int headerRow = 3;
        ws.Cell(headerRow, 1).Value = "STT";
        ws.Cell(headerRow, 2).Value = "Tên địa phương/Nhóm ngành";
        ws.Cell(headerRow, 3).Value = "Số lượng Nghề TT";
        StyleHeader(ws, headerRow, 3);

        int rowIdx = headerRow + 1;
        int stt = 1;
        int total = 0;

        foreach (var g in grouped)
        {
            ws.Cell(rowIdx, 1).Value = stt++;
            ws.Cell(rowIdx, 2).Value = g.IndustryGroupName;
            ws.Cell(rowIdx, 3).Value = g.Count;
            total += g.Count;
            rowIdx++;
        }

        // Dòng TỔNG CỘNG.
        ws.Cell(rowIdx, 1).Value = "";
        ws.Cell(rowIdx, 2).Value = "TỔNG CỘNG";
        ws.Cell(rowIdx, 3).Value = total;
        StyleTotalRow(ws, rowIdx, 3);

        ws.Columns().AdjustToContents();
        ws.Column(2).Width = Math.Max(ws.Column(2).Width, 35);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
