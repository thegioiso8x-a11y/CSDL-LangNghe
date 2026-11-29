using LangNghe.Application.Common;
using LangNghe.Application.Features.PeriodicMetric.Dtos;
using System;

namespace LangNghe.Application.Features.Workflow.Dtos;

public record SubmissionDto
{
    public long Id { get; init; }
    public int CraftVillageId { get; init; }
    public string VillageName { get; init; } = default!;
    public string ReportPeriod { get; init; } = default!;
    public byte CurrentStatus { get; init; }
    public string? Notes { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? SentToProvinceAt { get; init; }
    public DateTime? ApprovedByTinhAt { get; init; }
    public DateTime? PublishedAt { get; init; }
    public DateTime? RejectedAt { get; init; }
    public string? RejectionReason { get; init; }
    public int Version { get; init; }

    /// <summary>Danh sách tài liệu đính kèm của hồ sơ.</summary>
    public List<SubmissionAttachmentDto> Attachments { get; init; } = new();

    /// <summary>Chi tiết 47 chỉ tiêu định kỳ của hồ sơ (theo làng nghề + kỳ báo cáo).</summary>
    public MetricDto? PeriodicMetric { get; init; }
}

/// <summary>Tài liệu đính kèm của hồ sơ trình duyệt.</summary>
public record SubmissionAttachmentDto(string FileName, string FileUrl, long FileSize);

public record SubmissionFilterDto : PageRequest
{
    public int? CraftVillageId { get; set; }
    public byte? Status { get; set; }
    public string? ReportPeriod { get; set; }
}

public record RejectWorkflowDto(string Reason);

public record SubmitWorkflowDto(
    int CraftVillageId,
    string ReportPeriod,
    string? Notes,
    List<SubmissionAttachmentInputDto>? Attachments = null);

/// <summary>Thông tin tài liệu đính kèm do client gửi lên khi trình duyệt.</summary>
public record SubmissionAttachmentInputDto(string FileName, string FileUrl, long FileSize);
