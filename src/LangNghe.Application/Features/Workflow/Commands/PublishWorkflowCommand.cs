using LangNghe.Application.Common;
using System.Threading;
using System.Threading.Tasks;
using LangNghe.Domain.Constants;
using LangNghe.Application.Features.Notifications.Interfaces;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Application.Features.Workflow.Commands;

public record PublishWorkflowCommand(long Id) : IRequest<ApiResponse<bool>>;

public class PublishWorkflowCommandHandler : IRequestHandler<PublishWorkflowCommand, ApiResponse<bool>>
{
    private readonly ILangNgheDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationService _notificationService;
    private readonly IVillageOwnershipService _villageOwnership;

    public PublishWorkflowCommandHandler(
        ILangNgheDbContext context,
        ICurrentUserService currentUser,
        INotificationService notificationService,
        IVillageOwnershipService villageOwnership)
    {
        _context = context;
        _currentUser = currentUser;
        _notificationService = notificationService;
        _villageOwnership = villageOwnership;
    }

    public async Task<ApiResponse<bool>> Handle(PublishWorkflowCommand request, CancellationToken cancellationToken)
    {
        // Cho phép TW (1) và Tỉnh (2) thực hiện công bố.
        if (_currentUser.DataScope != 1 && _currentUser.DataScope != 2)
            throw new ForbiddenException("Chỉ cấp TW hoặc Tỉnh mới có quyền công bố.");

        var workflow = await _context.SubmissionWorkflows
            .AsTracking()
            .Include(x => x.CraftVillage)
            .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (workflow == null)
            throw new NotFoundException($"Không tìm thấy hồ sơ trình duyệt với định danh ({request.Id}).");

        if (workflow.CurrentStatus != 2)
            throw new BusinessException("Chỉ có thể công bố khi trạng thái là ApprovedProvince (2).");

        // Tỉnh (DataScope=2) chỉ được công bố làng nghề thuộc tỉnh mình.
        // ValidateVillageAccessAsync sẽ ném ForbiddenException/BusinessException nếu sai vùng.
        if (_currentUser.DataScope == 2)
        {
            if (workflow.CraftVillageId <= 0)
                throw new ForbiddenException("Không xác định được làng nghề của báo cáo để kiểm tra quyền.");

            await _villageOwnership.ValidateVillageAccessAsync(workflow.CraftVillageId, cancellationToken);
        }

        workflow.CurrentStatus = 3; // Published
        workflow.PublishedByTW = _currentUser.UserId;
        workflow.PublishedAt = System.DateTime.UtcNow;

        if (workflow.CraftVillage != null)
        {
            workflow.CraftVillage.IsPublished = true;
            workflow.CraftVillage.PublishedAt = System.DateTime.UtcNow;
            workflow.CraftVillage.Status = 1;
        }

        await _context.SaveChangesAsync(cancellationToken);

        var villageName = workflow.CraftVillage?.Name ?? "làng nghề";
        await _notificationService.CreateAsync(
            workflow.CreatedByXa,
            "Báo cáo đã được công bố",
            $"Báo cáo làng nghề {villageName} kỳ {workflow.ReportPeriod} đã được Bộ công bố chính thức",
            NotificationTypes.WorkflowPublish,
            "SubmissionWorkflow",
            workflow.Id.ToString(),
            $"/submissions/{workflow.Id}",
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Ok(true);
    }
}
