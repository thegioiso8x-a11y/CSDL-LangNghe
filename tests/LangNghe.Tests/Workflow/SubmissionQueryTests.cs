using AutoMapper;
using FluentAssertions;
using LangNghe.Application.Common;
using LangNghe.Application.Features.Workflow.Dtos;
using LangNghe.Application.Features.Workflow.Mappings;
using LangNghe.Application.Features.Workflow.Queries;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Infrastructure.Persistence;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Workflow;

public class SubmissionQueryTests
{
    private static LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);
        return db;
    }

    private static IMapper CreateMapper()
        => new MapperConfiguration(cfg => cfg.AddProfile<WorkflowProfile>()).CreateMapper();

    private static void SeedSubmission(
        LangNgheDbContext db,
        long id = 600,
        int villageId = TestData.Village1Id,
        byte status = 1,
        string? attachments = null)
    {
        db.SubmissionWorkflows.Add(new SubmissionWorkflow
        {
            Id = id,
            CraftVillageId = villageId,
            ReportPeriod = "2024",
            CurrentStatus = status,
            Attachments = attachments,
            CreatedByXa = 1,
            CreatedAt = DateTime.UtcNow,
            Version = 1,
        });
        db.SaveChanges();
    }

    [Fact]
    public async Task Tw_can_read_any_submission()
    {
        using var db = CreateDb();
        SeedSubmission(db, villageId: TestData.Village3Id);
        var handler = new GetSubmissionByIdQueryHandler(
            db, CreateMapper(), new FakeCurrentUserService { UserId = 900, DataScope = 1 });

        var response = await handler.Handle(new GetSubmissionByIdQuery(600), CancellationToken.None);

        response.Data!.Id.Should().Be(600);
        response.Data.VillageName.Should().Be("Làng Ba");
    }

    [Fact]
    public async Task Province_can_read_submission_of_own_province()
    {
        using var db = CreateDb();
        SeedSubmission(db);
        var handler = new GetSubmissionByIdQueryHandler(
            db, CreateMapper(),
            new FakeCurrentUserService { UserId = 901, DataScope = 2, RegionId = TestData.Province1Id });

        var response = await handler.Handle(new GetSubmissionByIdQuery(600), CancellationToken.None);

        response.Data!.Id.Should().Be(600);
    }

    [Fact]
    public async Task Province_cannot_read_submission_of_other_province()
    {
        using var db = CreateDb();
        SeedSubmission(db, villageId: TestData.Village3Id);
        var handler = new GetSubmissionByIdQueryHandler(
            db, CreateMapper(),
            new FakeCurrentUserService { UserId = 901, DataScope = 2, RegionId = TestData.Province1Id });

        var act = () => handler.Handle(new GetSubmissionByIdQuery(600), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Province_without_region_cannot_read_orphan_commune_submission()
    {
        using var db = CreateDb();
        db.Regions.Add(new Region { Id = 78, RegionCode = "07888", Name = "Xã mồ côi", LevelType = 2, ParentId = null, IsActive = true });
        db.CraftVillages.Add(new CraftVillage { Id = 310, VillageCode = "078888", Name = "Làng mồ côi", RegionId = 78 });
        db.SaveChanges();
        SeedSubmission(db, id: 601, villageId: 310);
        var handler = new GetSubmissionByIdQueryHandler(
            db, CreateMapper(), new FakeCurrentUserService { UserId = 901, DataScope = 2, RegionId = null });

        var act = () => handler.Handle(new GetSubmissionByIdQuery(601), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Commune_can_read_submission_of_own_commune()
    {
        using var db = CreateDb();
        SeedSubmission(db);
        var handler = new GetSubmissionByIdQueryHandler(
            db, CreateMapper(),
            new FakeCurrentUserService { UserId = 903, DataScope = 3, RegionId = TestData.Commune1Id });

        var response = await handler.Handle(new GetSubmissionByIdQuery(600), CancellationToken.None);

        response.Data!.Id.Should().Be(600);
    }

    [Fact]
    public async Task Commune_cannot_read_submission_of_other_commune()
    {
        using var db = CreateDb();
        SeedSubmission(db, villageId: TestData.Village2Id);
        var handler = new GetSubmissionByIdQueryHandler(
            db, CreateMapper(),
            new FakeCurrentUserService { UserId = 903, DataScope = 3, RegionId = TestData.Commune1Id });

        var act = () => handler.Handle(new GetSubmissionByIdQuery(600), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Null_data_scope_is_fail_closed()
    {
        using var db = CreateDb();
        SeedSubmission(db);
        var handler = new GetSubmissionByIdQueryHandler(
            db, CreateMapper(), new FakeCurrentUserService { DataScope = null });

        var act = () => handler.Handle(new GetSubmissionByIdQuery(600), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Không xác định được phạm vi dữ liệu*");
    }

    [Fact]
    public async Task Unknown_data_scope_is_fail_closed()
    {
        using var db = CreateDb();
        SeedSubmission(db);
        var handler = new GetSubmissionByIdQueryHandler(
            db, CreateMapper(), new FakeCurrentUserService { DataScope = 4, RegionId = TestData.Commune1Id });

        var act = () => handler.Handle(new GetSubmissionByIdQuery(600), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Phạm vi dữ liệu (DataScope) không hợp lệ*");
    }

    [Fact]
    public async Task Missing_submission_returns_not_found()
    {
        using var db = CreateDb();
        var handler = new GetSubmissionByIdQueryHandler(
            db, CreateMapper(), new FakeCurrentUserService { DataScope = 1 });

        var act = () => handler.Handle(new GetSubmissionByIdQuery(999_999), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Province_pending_list_returns_status_1_and_2_in_own_province_even_with_attachments_json()
    {
        using var db = CreateDb();
        const string json = @"[{""FileName"":""a.pdf"",""FileUrl"":""/uploads/a.pdf"",""FileSize"":123}]";
        SeedSubmission(db, id: 610, villageId: TestData.Village1Id, status: 1, attachments: json);
        SeedSubmission(db, id: 611, villageId: TestData.Village2Id, status: 2);
        SeedSubmission(db, id: 612, villageId: TestData.Village3Id, status: 1);
        var handler = new GetPendingSubmissionsQueryHandler(
            db, CreateMapper(),
            new FakeCurrentUserService { UserId = 901, DataScope = 2, RegionId = TestData.Province1Id });

        var response = await handler.Handle(
            new GetPendingSubmissionsQuery(new PageRequest { Page = 1, PageSize = 10 }), CancellationToken.None);

        response.Data!.TotalCount.Should().Be(2);
        response.Data.Items.Should().Contain(x => x.Id == 610);
        response.Data.Items.Should().Contain(x => x.Id == 611);
        response.Data.Items.Should().NotContain(x => x.Id == 612);
        response.Data.Items.Single(x => x.Id == 610).VillageName.Should().Be("Làng Một");
    }

    [Fact]
    public async Task Tw_pending_list_returns_status_1_and_2_nationwide()
    {
        using var db = CreateDb();
        SeedSubmission(db, id: 620, villageId: TestData.Village1Id, status: 1);
        SeedSubmission(db, id: 621, villageId: TestData.Village3Id, status: 2);
        var handler = new GetPendingSubmissionsQueryHandler(
            db, CreateMapper(), new FakeCurrentUserService { UserId = 900, DataScope = 1 });

        var response = await handler.Handle(
            new GetPendingSubmissionsQuery(new PageRequest { Page = 1, PageSize = 10 }), CancellationToken.None);

        response.Data!.TotalCount.Should().Be(2);
        response.Data.Items.Should().Contain(x => x.Id == 620);
        response.Data.Items.Should().Contain(x => x.Id == 621);
    }

    [Fact]
    public async Task Pending_list_null_data_scope_is_fail_closed()
    {
        using var db = CreateDb();
        SeedSubmission(db);
        var handler = new GetPendingSubmissionsQueryHandler(
            db, CreateMapper(), new FakeCurrentUserService { DataScope = null });

        var act = () => handler.Handle(
            new GetPendingSubmissionsQuery(new PageRequest { Page = 1, PageSize = 10 }), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Không xác định được phạm vi dữ liệu*");
    }

    [Fact]
    public async Task Pending_list_province_without_region_is_fail_closed()
    {
        using var db = CreateDb();
        SeedSubmission(db);
        var handler = new GetPendingSubmissionsQueryHandler(
            db, CreateMapper(), new FakeCurrentUserService { UserId = 901, DataScope = 2, RegionId = null });

        var act = () => handler.Handle(
            new GetPendingSubmissionsQuery(new PageRequest { Page = 1, PageSize = 10 }), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*RegionId*");
    }

    [Fact]
    public async Task Commune_pending_list_is_empty()
    {
        using var db = CreateDb();
        SeedSubmission(db, id: 630, villageId: TestData.Village1Id, status: 1);
        var handler = new GetPendingSubmissionsQueryHandler(
            db, CreateMapper(),
            new FakeCurrentUserService { UserId = 903, DataScope = 3, RegionId = TestData.Commune1Id });

        var response = await handler.Handle(
            new GetPendingSubmissionsQuery(new PageRequest { Page = 1, PageSize = 10 }), CancellationToken.None);

        response.Data!.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Submission_list_projects_successfully_with_attachments_json()
    {
        using var db = CreateDb();
        const string json = @"[{""FileName"":""a.pdf"",""FileUrl"":""/uploads/a.pdf"",""FileSize"":123}]";
        SeedSubmission(db, id: 640, villageId: TestData.Village1Id, status: 1, attachments: json);
        var handler = new GetSubmissionListQueryHandler(
            db, CreateMapper(),
            new FakeCurrentUserService { UserId = 901, DataScope = 2, RegionId = TestData.Province1Id });

        var response = await handler.Handle(
            new GetSubmissionListQuery(new SubmissionFilterDto { Page = 1, PageSize = 10 }), CancellationToken.None);

        response.Data!.Items.Should().ContainSingle(x => x.Id == 640);
    }
}
