using FluentAssertions;
using LangNghe.Application.Features.Workflow.Commands;
using LangNghe.Application.Features.Workflow.Dtos;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Infrastructure.Persistence;
using LangNghe.Infrastructure.Services;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Workflow;

public class WorkflowCommandTests
{
    private const int TwUserId = 900;
    private const int Province1UserId = 901;
    private const int Province2UserId = 902;
    private const int CommuneUserId = 903;

    private static LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);
        db.Users.AddRange(
            new Domain.Entities.User { Id = TwUserId, Username = "tw", PasswordHash = "H:x", DataScope = 1, IsActive = true },
            new Domain.Entities.User { Id = Province1UserId, Username = "tinh1", PasswordHash = "H:x", DataScope = 2, RegionId = TestData.Province1Id, IsActive = true },
            new Domain.Entities.User { Id = Province2UserId, Username = "tinh2", PasswordHash = "H:x", DataScope = 2, RegionId = TestData.Province2Id, IsActive = true },
            new Domain.Entities.User { Id = CommuneUserId, Username = "xa1", PasswordHash = "H:x", DataScope = 3, RegionId = TestData.Commune1Id, IsActive = true });
        db.VillagePeriodicMetrics.Add(new VillagePeriodicMetric
        {
            Id = 800,
            CraftVillageId = TestData.Village1Id,
            CommuneId = TestData.Commune1Id,
            ProvinceId = TestData.Province1Id,
            ReportPeriod = "2024",
            PeriodType = 1,
        });
        db.SaveChanges();
        return db;
    }

    private static SubmissionWorkflow SeedWorkflow(
        LangNgheDbContext db,
        long id = 700,
        byte status = 1,
        int villageId = TestData.Village1Id,
        string period = "2024")
    {
        var workflow = new SubmissionWorkflow
        {
            Id = id,
            CraftVillageId = villageId,
            ReportPeriod = period,
            CurrentStatus = status,
            CreatedByXa = CommuneUserId,
            CreatedAt = DateTime.UtcNow,
            Version = 1,
        };
        db.SubmissionWorkflows.Add(workflow);
        db.SaveChanges();
        return workflow;
    }

    private static FakeCurrentUserService Province1User()
        => new() { UserId = Province1UserId, DataScope = 2, RegionId = TestData.Province1Id };

    // ===== Submit =====

    [Fact]
    public async Task Submit_creates_workflow_in_pending_province_status_and_notifies_province()
    {
        using var db = CreateDb();
        var notifications = new RecordingNotificationService();
        var handler = new SubmitWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = CommuneUserId, DataScope = 3, RegionId = TestData.Commune1Id },
            new SpyVillageOwnershipService(), notifications);

        var response = await handler.Handle(
            new SubmitWorkflowCommand(new SubmitWorkflowDto(TestData.Village1Id, "2024", "ghi chú")),
            CancellationToken.None);

        response.Data.Should().BePositive();
        var workflow = db.SubmissionWorkflows.Single();
        workflow.CurrentStatus.Should().Be(1);
        workflow.Version.Should().Be(1);
        workflow.SentToProvinceAt.Should().NotBeNull();
        workflow.Notes.Should().Be("ghi chú");
        notifications.CreatedBulk.Should().ContainSingle(b => b.Title.Contains("chờ duyệt"));
    }

    [Fact]
    public async Task Submit_requires_metric_for_period()
    {
        using var db = CreateDb();
        var handler = new SubmitWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = CommuneUserId }, new SpyVillageOwnershipService(),
            new RecordingNotificationService());

        var act = () => handler.Handle(
            new SubmitWorkflowCommand(new SubmitWorkflowDto(TestData.Village1Id, "2023", null)),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*chưa có dữ liệu báo cáo*");
    }

    [Fact]
    public async Task Submit_checks_village_ownership()
    {
        using var db = CreateDb();
        var ownership = new SpyVillageOwnershipService { DenyVillageAccessWhen = id => id == TestData.Village1Id };
        var handler = new SubmitWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = CommuneUserId }, ownership,
            new RecordingNotificationService());

        var act = () => handler.Handle(
            new SubmitWorkflowCommand(new SubmitWorkflowDto(TestData.Village1Id, "2024", null)),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
        ownership.VillageAccessCalls.Should().Contain(TestData.Village1Id);
    }

    [Fact]
    public async Task Submit_when_already_pending_is_rejected()
    {
        using var db = CreateDb();
        SeedWorkflow(db, status: 1);
        var handler = new SubmitWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = CommuneUserId }, new SpyVillageOwnershipService(),
            new RecordingNotificationService());

        var act = () => handler.Handle(
            new SubmitWorkflowCommand(new SubmitWorkflowDto(TestData.Village1Id, "2024", null)),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*không cho phép trình duyệt*");
    }

    [Fact]
    public async Task Submit_resubmits_rejected_workflow_and_increments_version()
    {
        using var db = CreateDb();
        var existing = SeedWorkflow(db, status: 9);
        var handler = new SubmitWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = CommuneUserId }, new SpyVillageOwnershipService(),
            new RecordingNotificationService());

        await handler.Handle(
            new SubmitWorkflowCommand(new SubmitWorkflowDto(TestData.Village1Id, "2024", "làm lại")),
            CancellationToken.None);

        var workflow = db.SubmissionWorkflows.Single(w => w.Id == existing.Id);
        workflow.CurrentStatus.Should().Be(1);
        workflow.Version.Should().Be(2);
        workflow.Notes.Should().Be("làm lại");
    }

    // ===== Approve =====

    [Fact]
    public async Task Approve_by_own_province_moves_to_approved()
    {
        using var db = CreateDb();
        SeedWorkflow(db);
        var notifications = new RecordingNotificationService();
        var handler = new ApproveWorkflowCommandHandler(db, Province1User(), notifications);

        var response = await handler.Handle(new ApproveWorkflowCommand(700), CancellationToken.None);

        response.Data.Should().BeTrue();
        var workflow = db.SubmissionWorkflows.Single();
        workflow.CurrentStatus.Should().Be(2);
        workflow.ApprovedByTinh.Should().Be(Province1UserId);
        workflow.ApprovedByTinhAt.Should().NotBeNull();
        notifications.Created.Should().Contain(n => n.UserId == CommuneUserId);
        notifications.CreatedBulk.Should().Contain(b => b.UserIds.Contains(TwUserId));
    }

    [Fact]
    public async Task Approve_by_tw_succeeds_for_any_province()
    {
        using var db = CreateDb();
        SeedWorkflow(db, villageId: TestData.Village3Id);
        var handler = new ApproveWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = TwUserId, DataScope = 1 }, new RecordingNotificationService());

        var response = await handler.Handle(new ApproveWorkflowCommand(700), CancellationToken.None);

        response.Data.Should().BeTrue();
        var workflow = db.SubmissionWorkflows.Single();
        workflow.CurrentStatus.Should().Be(2);
        workflow.ApprovedByTinh.Should().Be(TwUserId);
        workflow.ApprovedByTinhAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Approve_by_commune_is_forbidden()
    {
        using var db = CreateDb();
        SeedWorkflow(db);
        var handler = new ApproveWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = CommuneUserId, DataScope = 3, RegionId = TestData.Commune1Id },
            new RecordingNotificationService());

        var act = () => handler.Handle(new ApproveWorkflowCommand(700), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
        db.SubmissionWorkflows.Single().CurrentStatus.Should().Be(1);
    }

    [Fact]
    public async Task Approve_village_of_other_province_is_forbidden()
    {
        using var db = CreateDb();
        SeedWorkflow(db);
        var handler = new ApproveWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = Province2UserId, DataScope = 2, RegionId = TestData.Province2Id },
            new RecordingNotificationService());

        var act = () => handler.Handle(new ApproveWorkflowCommand(700), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
        db.SubmissionWorkflows.Single().CurrentStatus.Should().Be(1);
    }

    [Fact]
    public async Task Approve_wrong_status_is_rejected()
    {
        using var db = CreateDb();
        SeedWorkflow(db, status: 2);
        var handler = new ApproveWorkflowCommandHandler(db, Province1User(), new RecordingNotificationService());

        var act = () => handler.Handle(new ApproveWorkflowCommand(700), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*PendingProvince*");
    }

    [Fact]
    public async Task Approve_missing_workflow_returns_not_found()
    {
        using var db = CreateDb();
        var handler = new ApproveWorkflowCommandHandler(db, Province1User(), new RecordingNotificationService());

        var act = () => handler.Handle(new ApproveWorkflowCommand(999_999), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ===== Reject =====

    [Fact]
    public async Task Reject_sets_status_and_reason_and_notifies_creator()
    {
        using var db = CreateDb();
        SeedWorkflow(db);
        var notifications = new RecordingNotificationService();
        var handler = new RejectWorkflowCommandHandler(db, Province1User(), notifications);

        var response = await handler.Handle(
            new RejectWorkflowCommand(700, new RejectWorkflowDto("Thiếu số liệu")), CancellationToken.None);

        response.Data.Should().BeTrue();
        var workflow = db.SubmissionWorkflows.Single();
        workflow.CurrentStatus.Should().Be(9);
        workflow.RejectionReason.Should().Be("Thiếu số liệu");
        workflow.RejectedBy.Should().Be(Province1UserId);
        notifications.Created.Should().Contain(n => n.UserId == CommuneUserId && n.Title.Contains("từ chối"));
    }

    [Fact]
    public async Task Reject_requires_reason()
    {
        using var db = CreateDb();
        SeedWorkflow(db);
        var handler = new RejectWorkflowCommandHandler(db, Province1User(), new RecordingNotificationService());

        var act = () => handler.Handle(
            new RejectWorkflowCommand(700, new RejectWorkflowDto("   ")), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*lý do*");
        db.SubmissionWorkflows.Single().CurrentStatus.Should().Be(1);
    }

    [Fact]
    public async Task Reject_by_tw_succeeds_for_any_province()
    {
        using var db = CreateDb();
        SeedWorkflow(db, villageId: TestData.Village3Id);
        var handler = new RejectWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = TwUserId, DataScope = 1 }, new RecordingNotificationService());

        var response = await handler.Handle(
            new RejectWorkflowCommand(700, new RejectWorkflowDto("lý do")), CancellationToken.None);

        response.Data.Should().BeTrue();
        var workflow = db.SubmissionWorkflows.Single();
        workflow.CurrentStatus.Should().Be(9);
        workflow.RejectedBy.Should().Be(TwUserId);
    }

    // ===== Publish =====

    [Fact]
    public async Task Publish_by_tw_marks_workflow_and_village_published()
    {
        using var db = CreateDb();
        SeedWorkflow(db, status: 2);
        var handler = new PublishWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = TwUserId, DataScope = 1 },
            new RecordingNotificationService(), new SpyVillageOwnershipService());

        var response = await handler.Handle(new PublishWorkflowCommand(700), CancellationToken.None);

        response.Data.Should().BeTrue();
        db.SubmissionWorkflows.Single().CurrentStatus.Should().Be(3);
        var village = db.CraftVillages.Single(v => v.Id == TestData.Village1Id);
        village.IsPublished.Should().BeTrue();
        village.Status.Should().Be(1);
    }

    [Fact]
    public async Task Publish_requires_approved_status()
    {
        using var db = CreateDb();
        SeedWorkflow(db, status: 1);
        var handler = new PublishWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = TwUserId, DataScope = 1 },
            new RecordingNotificationService(), new SpyVillageOwnershipService());

        var act = () => handler.Handle(new PublishWorkflowCommand(700), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*ApprovedProvince*");
    }

    [Fact]
    public async Task Publish_by_commune_is_forbidden()
    {
        using var db = CreateDb();
        SeedWorkflow(db, status: 2);
        var handler = new PublishWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = CommuneUserId, DataScope = 3, RegionId = TestData.Commune1Id },
            new RecordingNotificationService(), new SpyVillageOwnershipService());

        var act = () => handler.Handle(new PublishWorkflowCommand(700), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Publish_by_province_for_other_province_village_is_blocked()
    {
        using var db = CreateDb();
        SeedWorkflow(db, status: 2);
        var user = new FakeCurrentUserService { UserId = Province2UserId, DataScope = 2, RegionId = TestData.Province2Id };
        var handler = new PublishWorkflowCommandHandler(
            db, user, new RecordingNotificationService(), new VillageOwnershipService(user, db));

        var act = () => handler.Handle(new PublishWorkflowCommand(700), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
        db.SubmissionWorkflows.Single().CurrentStatus.Should().Be(2);
    }

    [Fact]
    public async Task Publish_by_province_for_own_village_succeeds()
    {
        using var db = CreateDb();
        SeedWorkflow(db, status: 2);
        var user = Province1User();
        var handler = new PublishWorkflowCommandHandler(
            db, user, new RecordingNotificationService(), new VillageOwnershipService(user, db));

        var response = await handler.Handle(new PublishWorkflowCommand(700), CancellationToken.None);

        response.Data.Should().BeTrue();
        db.SubmissionWorkflows.Single().CurrentStatus.Should().Be(3);
    }

    [Fact]
    public async Task Approve_rejects_province_user_without_region()
    {
        using var db = CreateDb();
        SeedWorkflow(db);
        var handler = new ApproveWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = 999, DataScope = 2, RegionId = null },
            new RecordingNotificationService());

        var act = () => handler.Handle(new ApproveWorkflowCommand(700), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>().WithMessage("*chưa được gán địa bàn*");
        db.SubmissionWorkflows.Single().CurrentStatus.Should().Be(1);
    }

    [Fact]
    public async Task Approve_rejects_orphan_commune_even_when_province_region_matches()
    {
        using var db = CreateDb();
        db.Regions.Add(new Region { Id = 77, RegionCode = "07999", Name = "Xã mồ côi", LevelType = 2, ParentId = null, IsActive = true });
        db.CraftVillages.Add(new CraftVillage { Id = 300, VillageCode = "079999", Name = "Làng mồ côi", RegionId = 77 });
        db.SaveChanges();
        SeedWorkflow(db, id: 701, status: 1, villageId: 300);
        var handler = new ApproveWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = 999, DataScope = 2, RegionId = null },
            new RecordingNotificationService());

        var act = () => handler.Handle(new ApproveWorkflowCommand(701), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
        db.SubmissionWorkflows.Single(w => w.Id == 701).CurrentStatus.Should().Be(1);
    }

    [Fact]
    public async Task Approve_rejects_orphan_commune_for_any_non_null_province()
    {
        using var db = CreateDb();
        db.Regions.Add(new Region { Id = 77, RegionCode = "07999", Name = "Xã mồ côi", LevelType = 2, ParentId = null, IsActive = true });
        db.CraftVillages.Add(new CraftVillage { Id = 300, VillageCode = "079999", Name = "Làng mồ côi", RegionId = 77 });
        db.SaveChanges();
        SeedWorkflow(db, id: 702, status: 1, villageId: 300);
        var handler = new ApproveWorkflowCommandHandler(
            db, Province1User(), new RecordingNotificationService());

        var act = () => handler.Handle(new ApproveWorkflowCommand(702), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
        db.SubmissionWorkflows.Single(w => w.Id == 702).CurrentStatus.Should().Be(1);
    }

    [Fact]
    public async Task Reject_rejects_province_user_without_region()
    {
        using var db = CreateDb();
        SeedWorkflow(db);
        var handler = new RejectWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = 999, DataScope = 2, RegionId = null },
            new RecordingNotificationService());

        var act = () => handler.Handle(
            new RejectWorkflowCommand(700, new RejectWorkflowDto("lý do")), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>().WithMessage("*chưa được gán địa bàn*");
        db.SubmissionWorkflows.Single().CurrentStatus.Should().Be(1);
    }

    [Fact]
    public async Task Submit_without_authenticated_user_throws_domain_unauthorized()
    {
        using var db = CreateDb();
        var handler = new SubmitWorkflowCommandHandler(
            db, new FakeCurrentUserService { UserId = null }, new SpyVillageOwnershipService(),
            new RecordingNotificationService());

        var act = () => handler.Handle(
            new SubmitWorkflowCommand(new SubmitWorkflowDto(TestData.Village1Id, "2024", null)),
            CancellationToken.None);

        // Phải là UnauthorizedException của Domain (middleware map 401), không phải UnauthorizedAccessException (500).
        await act.Should().ThrowAsync<UnauthorizedException>();
        db.SubmissionWorkflows.Should().BeEmpty();
    }

    [Fact]
    public async Task Publish_by_province_without_region_is_blocked()
    {
        using var db = CreateDb();
        SeedWorkflow(db, status: 2);
        var user = new FakeCurrentUserService { UserId = 999, DataScope = 2, RegionId = null };
        var handler = new PublishWorkflowCommandHandler(
            db, user, new RecordingNotificationService(), new VillageOwnershipService(user, db));

        var act = () => handler.Handle(new PublishWorkflowCommand(700), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
        db.SubmissionWorkflows.Single().CurrentStatus.Should().Be(2);
    }
}
