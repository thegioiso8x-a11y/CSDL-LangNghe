using LangNghe.Application.Common;
using System.Threading;
using System.Threading.Tasks;
using LangNghe.Domain.Constants;
using LangNghe.Application.Features.Notifications.Interfaces;
using LangNghe.Application.Features.Workflow.Dtos;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Application.Features.Workflow.Commands;

public record RejectWorkflowCommand(long Id, RejectWorkflowDto Dto) : IRequest<ApiResponse<bool>>;

public class RejectWorkflowCommandHandler : IRequestHandler<RejectWorkflowCommand, ApiResponse<bool>>
{
    private readonly ILangNgheDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationService _notificationService;

    public RejectWorkflowCommandHandler(
        ILangNgheDbContext context,
        ICurrentUserService currentUser,
        INotificationService notificationService)
    {
        _context = context;
        _currentUser = currentUser;
        _notificationService = notificationService;
    }

    public async Task<ApiResponse<bool>> Handle(RejectWorkflowCommand request, CancellationToken cancellationToken)
    {
        var dataScope = _currentUser.DataScope;
        // Cho phép TW (1) và Tỉnh (2) thực hiện từ chối.
        if (dataScope is not (1 or 2))
            throw new ForbiddenException("Chỉ cấp TW hoặc Tỉnh mới có quyền từ chối.");

        var workflow = await _context.SubmissionWorkflows
            .AsTracking()
            .Include(x => x.CraftVillage!)
            .ThenInclude(x => x.Region!)
            .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (workflow == null)
            throw new NotFoundException($"Không tìm thấy hồ sơ trình duyệt với định danh ({request.Id}).");

        if (workflow.CurrentStatus != 1)
            throw new BusinessException("Chỉ có thể từ chối khi trạng thái là PendingProvince (1).");

        if (dataScope == 2)
        {
            if (!_currentUser.RegionId.HasValue)
                throw new ForbiddenException("Tài khoản cấp Tỉnh chưa được gán địa bàn nên không thể xử lý hồ sơ.");

            // Địa bàn "mồ côi" (ParentId null) không được coi là khớp với RegionId null.
            var villageProvinceId = workflow.CraftVillage?.Region?.ParentId;
            if (villageProvinceId is null || villageProvinceId != _currentUser.RegionId)
                throw new ForbiddenException("Làng nghề không thuộc quản lý của Tỉnh này.");
        }

        if (string.IsNullOrWhiteSpace(request.Dto.Reason))
            throw new BusinessException("Phải nhập lý do từ chối.");

        workflow.CurrentStatus = 9; // Rejected
        workflow.RejectedBy = _currentUser.UserId;
        workflow.RejectedAt = System.DateTime.UtcNow;
        workflow.RejectionReason = request.Dto.Reason;

        await _context.SaveChangesAsync(cancellationToken);

        var villageName = workflow.CraftVillage?.Name ?? "làng nghề";
        await _notificationService.CreateAsync(
            workflow.CreatedByXa,
            "Báo cáo bị từ chối",
            $"Báo cáo làng nghề {villageName} kỳ {workflow.ReportPeriod} bị từ chối. Lý do: {workflow.RejectionReason}",
            NotificationTypes.WorkflowReject,
            "SubmissionWorkflow",
            workflow.Id.ToString(),
            $"/submissions/{workflow.Id}",
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Ok(true);
    }
}
