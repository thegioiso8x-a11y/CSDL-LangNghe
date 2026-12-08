using System.Text.Json;
using FluentAssertions;
using LangNghe.Application.Features.Notifications.Services;
using LangNghe.Application.Features.Workflow.Commands;
using LangNghe.Application.Features.Workflow.Dtos;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Tests.Integration;

[Trait("Category", "Integration")]
[Collection(SqlServerIntegrationCollection.Name)]
public class WorkflowAuditIntegrationTests : SqlServerIntegrationTestBase
{
    public WorkflowAuditIntegrationTests(SqlServerTestFixture fixture) : base(fixture)
    {
    }

    private sealed record SeedData(
        Region Province1,
        Region Province2,
        Region Commune1,
        Region Commune2,
        Region Commune3,
        CraftVillage Village1,
        User Tw,
        User Province1User,
        User Province2User,
        User Commune1User);

    private async Task<SeedData> SeedAsync()
    {
        var p1 = new Region { RegionCode = SqlServerTestFixture.UniqueCode("ITP"), Name = "Tỉnh IT 1", LevelType = 1, IsActive = true };
        var p2 = new Region { RegionCode = SqlServerTestFixture.UniqueCode("ITP"), Name = "Tỉnh IT 2", LevelType = 1, IsActive = true };
        Db.Regions.AddRange(p1, p2);
        await Db.SaveChangesAsync();

        var c1 = new Region { RegionCode = SqlServerTestFixture.UniqueCode("ITC"), Name = "Xã IT 1", LevelType = 2, ParentId = p1.Id, IsActive = true };
        var c2 = new Region { RegionCode = SqlServerTestFixture.UniqueCode("ITC"), Name = "Xã IT 2", LevelType = 2, ParentId = p1.Id, IsActive = true };
        var c3 = new Region { RegionCode = SqlServerTestFixture.UniqueCode("ITC"), Name = "Xã IT 3", LevelType = 2, ParentId = p2.Id, IsActive = true };
        Db.Regions.AddRange(c1, c2, c3);
        await Db.SaveChangesAsync();

        var village1 = new CraftVillage { VillageCode = NewVillageCode(), Name = "Làng IT 1", RegionId = c1.Id };
        var village2 = new CraftVillage { VillageCode = NewVillageCode(), Name = "Làng IT 2", RegionId = c2.Id };
        var village3 = new CraftVillage { VillageCode = NewVillageCode(), Name = "Làng IT 3", RegionId = c3.Id };
        Db.CraftVillages.AddRange(village1, village2, village3);

        // Phải lưu trước để CraftVillage.Id nhận khóa IDENTITY thật từ SQL Server;
        // nếu không, VillagePeriodicMetric.CraftVillageId sẽ là 0 và vi phạm FK_FactVillage_Village.
        await Db.SaveChangesAsync();

        var tw = new User { Username = SqlServerTestFixture.UniqueCode("it_tw_"), PasswordHash = "x", DataScope = 1, IsActive = true };
        var tinh1 = new User { Username = SqlServerTestFixture.UniqueCode("it_t1_"), PasswordHash = "x", DataScope = 2, RegionId = p1.Id, IsActive = true };
        var tinh2 = new User { Username = SqlServerTestFixture.UniqueCode("it_t2_"), PasswordHash = "x", DataScope = 2, RegionId = p2.Id, IsActive = true };
        var xa1 = new User { Username = SqlServerTestFixture.UniqueCode("it_x1_"), PasswordHash = "x", DataScope = 3, RegionId = c1.Id, IsActive = true };
        Db.Users.AddRange(tw, tinh1, tinh2, xa1);

        Db.VillagePeriodicMetrics.Add(new VillagePeriodicMetric
        {
            CraftVillageId = village1.Id,
            CommuneId = c1.Id,
            ProvinceId = p1.Id,
            ReportPeriod = "2024",
            PeriodType = 1,
            Revenue = 1_000_000m,
            TotalLabor = 10,
            HouseholdCount = 5,
            ActiveMonths = 12,
            ImportedAt = DateTime.UtcNow,
        });

        await Db.SaveChangesAsync();
        return new SeedData(p1, p2, c1, c2, c3, village1, tw, tinh1, tinh2, xa1);
    }

    [IntegrationFact]
    public async Task Workflow_lifecycle_persists_status_attachments_notifications_and_audit()
    {
        var seed = await SeedAsync();
        var ownership = new VillageOwnershipService(Actor, Db);
        var notifications = new NotificationService(Db);

        // ===== Xã submit: 0 -> 1 =====
        Actor.UserId = seed.Commune1User.Id;
        Actor.DataScope = 3;
        Actor.RegionId = seed.Commune1.Id;

        var submit = new SubmitWorkflowCommandHandler(Db, Actor, ownership, notifications);
        var submitResponse = await submit.Handle(
            new SubmitWorkflowCommand(new SubmitWorkflowDto(seed.Village1.Id, "2024", "bản đầu")),
            CancellationToken.None);
        var workflowId = submitResponse.Data;

        var workflow = await Db.SubmissionWorkflows.AsNoTracking().SingleAsync(x => x.Id == workflowId);
        workflow.CurrentStatus.Should().Be(1);
        workflow.Version.Should().Be(1);
        workflow.SentToProvinceAt.Should().NotBeNull();

        (await Db.Notifications.AsNoTracking().Where(n => n.UserId == seed.Province1User.Id).ToListAsync())
            .Should().Contain(n => n.Title.Contains("chờ duyệt"));

        // ===== Tỉnh reject: bắt buộc lý do, 1 -> 9 =====
        Actor.UserId = seed.Province1User.Id;
        Actor.DataScope = 2;
        Actor.RegionId = seed.Province1.Id;
        var reject = new RejectWorkflowCommandHandler(Db, Actor, notifications);

        var rejectWithoutReason = () => reject.Handle(
            new RejectWorkflowCommand(workflowId, new RejectWorkflowDto("   ")), CancellationToken.None);
        await rejectWithoutReason.Should().ThrowAsync<BusinessException>().WithMessage("*lý do*");

        await reject.Handle(
            new RejectWorkflowCommand(workflowId, new RejectWorkflowDto("Thiếu số liệu")), CancellationToken.None);

        workflow = await Db.SubmissionWorkflows.AsNoTracking().SingleAsync(x => x.Id == workflowId);
        workflow.CurrentStatus.Should().Be(9);
        workflow.RejectionReason.Should().Be("Thiếu số liệu");

        // ===== Xã submit lại kèm minh chứng: 9 -> 1 =====
        Actor.UserId = seed.Commune1User.Id;
        Actor.DataScope = 3;
        Actor.RegionId = seed.Commune1.Id;

        await submit.Handle(new SubmitWorkflowCommand(new SubmitWorkflowDto(
            seed.Village1.Id,
            "2024",
            "bổ sung minh chứng",
            new List<SubmissionAttachmentInputDto>
            {
                new("chung-tu.pdf", "/uploads/submissions/it-chung-tu.pdf", 2048),
            })), CancellationToken.None);

        workflow = await Db.SubmissionWorkflows.AsNoTracking().SingleAsync(x => x.Id == workflowId);
        workflow.CurrentStatus.Should().Be(1);
        workflow.Version.Should().Be(2);
        workflow.Attachments.Should().NotBeNullOrWhiteSpace();
        workflow.Attachments.Should().Contain("it-chung-tu.pdf");
        JsonDocument.Parse(workflow.Attachments!).RootElement.GetArrayLength().Should().Be(1);

        // ===== Chặn chéo tỉnh: tỉnh khác không được duyệt =====
        Actor.UserId = seed.Province2User.Id;
        Actor.DataScope = 2;
        Actor.RegionId = seed.Province2.Id;
        var approve = new ApproveWorkflowCommandHandler(Db, Actor, notifications);

        var crossProvince = () => approve.Handle(new ApproveWorkflowCommand(workflowId), CancellationToken.None);
        await crossProvince.Should().ThrowAsync<ForbiddenException>();

        // ===== Tỉnh đúng duyệt: 1 -> 2 =====
        Actor.UserId = seed.Province1User.Id;
        Actor.DataScope = 2;
        Actor.RegionId = seed.Province1.Id;
        await approve.Handle(new ApproveWorkflowCommand(workflowId), CancellationToken.None);

        workflow = await Db.SubmissionWorkflows.AsNoTracking().SingleAsync(x => x.Id == workflowId);
        workflow.CurrentStatus.Should().Be(2);
        workflow.ApprovedByTinh.Should().Be(seed.Province1User.Id);

        // ===== TW công bố: 2 -> 3 =====
        Actor.UserId = seed.Tw.Id;
        Actor.DataScope = 1;
        Actor.RegionId = null;
        var publish = new PublishWorkflowCommandHandler(Db, Actor, notifications, ownership);
        await publish.Handle(new PublishWorkflowCommand(workflowId), CancellationToken.None);

        workflow = await Db.SubmissionWorkflows.AsNoTracking().SingleAsync(x => x.Id == workflowId);
        workflow.CurrentStatus.Should().Be(3);
        workflow.PublishedByTW.Should().Be(seed.Tw.Id);

        var village = await Db.CraftVillages.AsNoTracking().SingleAsync(x => x.Id == seed.Village1.Id);
        village.IsPublished.Should().BeTrue();
        village.PublishedAt.Should().NotBeNull();

        // ===== Sys_Notifications: đủ thông báo cho các bước =====
        var notificationsForCreator = await Db.Notifications.AsNoTracking()
            .Where(n => n.UserId == seed.Commune1User.Id)
            .ToListAsync();
        notificationsForCreator.Should().Contain(n => n.Title.Contains("từ chối"));
        notificationsForCreator.Should().Contain(n => n.Title.Contains("phê duyệt"));
        notificationsForCreator.Should().Contain(n => n.Title.Contains("công bố"));

        // ===== Sys_AuditLog: EntityId thật dương, JSON Old/New hợp lệ =====
        var auditLogs = await Db.AuditLogs.AsNoTracking()
            .Where(a => a.EntityName == nameof(SubmissionWorkflow) && a.EntityId == workflowId.ToString())
            .ToListAsync();

        auditLogs.Should().NotBeEmpty();
        auditLogs.Select(a => a.Action).Should().Contain("Create").And.Contain("Update");

        foreach (var log in auditLogs)
        {
            long.TryParse(log.EntityId, out var parsedId).Should().BeTrue();
            parsedId.Should().Be(workflowId);
            parsedId.Should().BePositive();

            if (log.NewValues != null)
            {
                using var doc = JsonDocument.Parse(log.NewValues);
                doc.RootElement.ValueKind.Should().Be(JsonValueKind.Object);
            }
        }

        auditLogs.Should().Contain(a => a.Action == "Update" && a.OldValues != null && a.NewValues != null);
        auditLogs.Any(a => a.NewValues != null && a.NewValues.Contains("\"CurrentStatus\"")).Should().BeTrue();
    }

    [IntegrationFact]
    public async Task Province_without_region_cannot_approve_submission()
    {
        var seed = await SeedAsync();
        var notifications = new NotificationService(Db);

        Actor.UserId = seed.Commune1User.Id;
        Actor.DataScope = 3;
        Actor.RegionId = seed.Commune1.Id;
        var ownership = new VillageOwnershipService(Actor, Db);
        var submit = new SubmitWorkflowCommandHandler(Db, Actor, ownership, notifications);
        var response = await submit.Handle(
            new SubmitWorkflowCommand(new SubmitWorkflowDto(seed.Village1.Id, "2024", null)), CancellationToken.None);

        Actor.UserId = seed.Province1User.Id;
        Actor.DataScope = 2;
        Actor.RegionId = null;
        var approve = new ApproveWorkflowCommandHandler(Db, Actor, notifications);

        var act = () => approve.Handle(new ApproveWorkflowCommand(response.Data), CancellationToken.None);
        await act.Should().ThrowAsync<ForbiddenException>().WithMessage("*chưa được gán địa bàn*");

        var workflow = await Db.SubmissionWorkflows.AsNoTracking().SingleAsync(x => x.Id == response.Data);
        workflow.CurrentStatus.Should().Be(1);
    }
}
