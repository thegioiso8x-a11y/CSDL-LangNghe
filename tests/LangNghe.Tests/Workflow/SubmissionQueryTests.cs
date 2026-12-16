using AutoMapper;
using FluentAssertions;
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

    private static void SeedSubmission(LangNgheDbContext db, long id = 600, int villageId = TestData.Village1Id)
    {
        db.SubmissionWorkflows.Add(new SubmissionWorkflow
        {
            Id = id,
            CraftVillageId = villageId,
            ReportPeriod = "2024",
            CurrentStatus = 1,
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
}
