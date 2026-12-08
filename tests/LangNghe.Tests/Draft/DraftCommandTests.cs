using AutoMapper;
using FluentAssertions;
using LangNghe.Application.Features.Draft.Commands;
using LangNghe.Application.Features.Draft.Dtos;
using LangNghe.Application.Features.Draft.Mappings;
using LangNghe.Application.Features.Draft.Queries;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Infrastructure.Persistence;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Drafts;

public class DraftCommandTests
{
    private const int OwnerId = 301;
    private const int OtherUserId = 302;

    private static LangNgheDbContext CreateDb()
    {
        var db = TestDb.Create();
        TestData.SeedData(db);
        return db;
    }

    private static VillageDraft SeedDraft(LangNgheDbContext db, long id = 50, int ownerId = OwnerId)
    {
        var draft = new VillageDraft
        {
            Id = id,
            CraftVillageId = TestData.Village1Id,
            DraftVillageCode = "019901",
            DraftData = "{\"name\":\"nháp\"}",
            CreatedByUserId = ownerId,
            CreatedAt = FakeDateTimeProvider.FixedUtc.AddDays(-1),
            UpdatedAt = FakeDateTimeProvider.FixedUtc.AddDays(-1),
            DraftStatus = 0,
        };
        db.VillageDrafts.Add(draft);
        db.SaveChanges();
        return draft;
    }

    private static IMapper CreateMapper()
        => new MapperConfiguration(cfg => cfg.AddProfile<DraftProfile>()).CreateMapper();

    [Fact]
    public async Task SaveDraft_creates_new_draft_for_current_user()
    {
        using var db = CreateDb();
        var handler = new SaveDraftCommandHandler(db, new FakeCurrentUserService { UserId = OwnerId });

        var response = await handler.Handle(
            new SaveDraftCommand(new SaveDraftDto(TestData.Village1Id, "019901", "{\"a\":1}")),
            CancellationToken.None);

        response.Data.Should().BePositive();
        var draft = db.VillageDrafts.Single();
        draft.CreatedByUserId.Should().Be(OwnerId);
        draft.DraftStatus.Should().Be(0);
        draft.DraftData.Should().Be("{\"a\":1}");
    }

    [Fact]
    public async Task SaveDraft_upserts_when_same_user_and_village()
    {
        using var db = CreateDb();
        var existing = SeedDraft(db);
        var handler = new SaveDraftCommandHandler(db, new FakeCurrentUserService { UserId = OwnerId });

        var response = await handler.Handle(
            new SaveDraftCommand(new SaveDraftDto(TestData.Village1Id, "019901", "{\"a\":2}")),
            CancellationToken.None);

        response.Data.Should().Be(existing.Id);
        db.VillageDrafts.Should().HaveCount(1);
        db.VillageDrafts.Single().DraftData.Should().Be("{\"a\":2}");
    }

    [Fact]
    public async Task SaveDraft_without_authenticated_user_is_rejected()
    {
        using var db = CreateDb();
        var handler = new SaveDraftCommandHandler(db, new FakeCurrentUserService { UserId = null });

        var act = () => handler.Handle(
            new SaveDraftCommand(new SaveDraftDto(TestData.Village1Id, "019901", "{}")),
            CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
        db.VillageDrafts.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteDraft_removes_own_draft()
    {
        using var db = CreateDb();
        SeedDraft(db);
        var handler = new DeleteDraftCommandHandler(db, new FakeCurrentUserService { UserId = OwnerId });

        var response = await handler.Handle(new DeleteDraftCommand(50), CancellationToken.None);

        response.Data.Should().BeTrue();
        db.VillageDrafts.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteDraft_of_other_user_returns_not_found()
    {
        using var db = CreateDb();
        SeedDraft(db);
        var handler = new DeleteDraftCommandHandler(db, new FakeCurrentUserService { UserId = OtherUserId });

        var act = () => handler.Handle(new DeleteDraftCommand(50), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        db.VillageDrafts.Should().HaveCount(1);
    }

    [Fact]
    public async Task SubmitDraft_marks_status_and_submitted_at()
    {
        using var db = CreateDb();
        SeedDraft(db);
        var handler = new SubmitDraftCommandHandler(db, new FakeCurrentUserService { UserId = OwnerId });

        await handler.Handle(new SubmitDraftCommand(50), CancellationToken.None);

        var draft = db.VillageDrafts.Single();
        draft.DraftStatus.Should().Be(1);
        draft.SubmittedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task SubmitDraft_of_other_user_is_rejected()
    {
        using var db = CreateDb();
        SeedDraft(db);
        var handler = new SubmitDraftCommandHandler(db, new FakeCurrentUserService { UserId = OtherUserId });

        var act = () => handler.Handle(new SubmitDraftCommand(50), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        db.VillageDrafts.Single().DraftStatus.Should().Be(0);
    }

    [Fact]
    public async Task GetDraftById_returns_own_draft()
    {
        using var db = CreateDb();
        SeedDraft(db);
        var handler = new GetDraftByIdQueryHandler(
            db, CreateMapper(), new FakeCurrentUserService { UserId = OwnerId });

        var response = await handler.Handle(new GetDraftByIdQuery(50), CancellationToken.None);

        response.Data!.Id.Should().Be(50);
        response.Data!.CreatedByUserId.Should().Be(OwnerId);
    }

    [Fact]
    public async Task GetDraftById_rejects_draft_of_other_user()
    {
        using var db = CreateDb();
        SeedDraft(db, ownerId: OwnerId);
        var handler = new GetDraftByIdQueryHandler(
            db, CreateMapper(), new FakeCurrentUserService { UserId = OtherUserId });

        var act = () => handler.Handle(new GetDraftByIdQuery(50), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetDraftById_without_authenticated_user_is_unauthorized()
    {
        using var db = CreateDb();
        SeedDraft(db);
        var handler = new GetDraftByIdQueryHandler(
            db, CreateMapper(), new FakeCurrentUserService { UserId = null });

        var act = () => handler.Handle(new GetDraftByIdQuery(50), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task GetDraftById_missing_draft_returns_not_found()
    {
        using var db = CreateDb();
        var handler = new GetDraftByIdQueryHandler(
            db, CreateMapper(), new FakeCurrentUserService { UserId = OwnerId });

        var act = () => handler.Handle(new GetDraftByIdQuery(999_999), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
