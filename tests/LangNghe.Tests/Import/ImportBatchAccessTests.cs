using FluentAssertions;
using LangNghe.Application.Features.Import.Commands;
using LangNghe.Application.Features.Import.Services;
using LangNghe.Application.Features.Village.Services;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace LangNghe.Tests.Import;

public class ImportBatchAccessTests
{
    private static ImportHistory SeedHistory(
        LangNghe.Infrastructure.Persistence.LangNgheDbContext db,
        Guid id,
        int uploadedByRegionId,
        byte status = 1)
    {
        var history = new ImportHistory
        {
            Id = id,
            FileName = "batch.xlsx",
            TemplateCode = "V1_MINIMAL",
            ImportMode = "MERGE",
            UploadedBy = 1,
            UploadedByRegionId = uploadedByRegionId,
            Status = status,
            StartedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
        };
        db.ImportHistories.Add(history);
        db.SaveChanges();
        return history;
    }

    private static ExcelImportService CreateImportService(
        LangNghe.Infrastructure.Persistence.LangNgheDbContext db,
        FakeCurrentUserService user)
        => new(
            new ExcelTemplateService(db, user),
            db,
            user,
            new SpyVillageOwnershipService(),
            new VillageIdentifierGenerator(db),
            NullLogger<ExcelImportService>.Instance);

    [Fact]
    public async Task Preview_allows_batch_of_own_commune()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var batchId = Guid.NewGuid();
        SeedHistory(db, batchId, TestData.Commune1Id);
        db.RawImportStagings.Add(new RawImportStaging
        {
            ImportBatchId = batchId,
            RowNumber = 2,
            RawData = "{}",
            ValidationStatus = 1,
            CreatedAt = DateTime.UtcNow,
        });
        db.SaveChanges();
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune1Id };

        var rows = await CreateImportService(db, user).PreviewAsync(batchId, CancellationToken.None);

        rows.Should().HaveCount(1);
    }

    [Fact]
    public async Task Preview_rejects_batch_of_other_commune()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var batchId = Guid.NewGuid();
        SeedHistory(db, batchId, TestData.Commune1Id);
        var user = new FakeCurrentUserService { DataScope = 3, RegionId = TestData.Commune2Id };

        var act = () => CreateImportService(db, user).PreviewAsync(batchId, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task Preview_allows_province_to_view_batch_of_commune_in_own_province()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var batchId = Guid.NewGuid();
        SeedHistory(db, batchId, TestData.Commune1Id);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province1Id };

        var rows = await CreateImportService(db, user).PreviewAsync(batchId, CancellationToken.None);

        rows.Should().BeEmpty();
    }

    [Fact]
    public async Task Preview_rejects_province_viewing_batch_of_other_province()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var batchId = Guid.NewGuid();
        SeedHistory(db, batchId, TestData.Commune1Id);
        var user = new FakeCurrentUserService { DataScope = 2, RegionId = TestData.Province2Id };

        var act = () => CreateImportService(db, user).PreviewAsync(batchId, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task Preview_missing_batch_returns_not_found()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var user = new FakeCurrentUserService { DataScope = 1 };

        var act = () => CreateImportService(db, user).PreviewAsync(Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Preview_with_null_data_scope_is_fail_closed()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var batchId = Guid.NewGuid();
        SeedHistory(db, batchId, TestData.Commune1Id);
        var user = new FakeCurrentUserService { DataScope = null };

        var act = () => CreateImportService(db, user).PreviewAsync(batchId, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task Rollback_rejects_batch_of_other_region()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var batchId = Guid.NewGuid();
        SeedHistory(db, batchId, TestData.Commune1Id);
        var handler = new RollbackImportCommandHandler(db, new FakeCurrentUserService
        {
            DataScope = 3,
            RegionId = TestData.Commune2Id,
        });

        var act = () => handler.Handle(new RollbackImportCommand(batchId), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
        db.ImportHistories.Single(h => h.Id == batchId).Status.Should().Be(1);
    }

    [Fact]
    public async Task Rollback_allows_own_batch()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var batchId = Guid.NewGuid();
        SeedHistory(db, batchId, TestData.Commune1Id);
        var handler = new RollbackImportCommandHandler(db, new FakeCurrentUserService
        {
            DataScope = 3,
            RegionId = TestData.Commune1Id,
        });

        var result = await handler.Handle(new RollbackImportCommand(batchId), CancellationToken.None);

        result.Should().BeTrue();
        db.ImportHistories.Single(h => h.Id == batchId).Status.Should().Be(3);
    }

    [Fact]
    public async Task Rollback_allows_province_for_commune_batch_in_own_province()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var batchId = Guid.NewGuid();
        SeedHistory(db, batchId, TestData.Commune1Id);
        var handler = new RollbackImportCommandHandler(db, new FakeCurrentUserService
        {
            DataScope = 2,
            RegionId = TestData.Province1Id,
        });

        var result = await handler.Handle(new RollbackImportCommand(batchId), CancellationToken.None);

        result.Should().BeTrue();
    }
    [Fact]
    public async Task Preview_with_unknown_data_scope_is_fail_closed()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var batchId = Guid.NewGuid();
        SeedHistory(db, batchId, TestData.Commune1Id);
        var user = new FakeCurrentUserService { DataScope = 4, RegionId = TestData.Commune1Id };

        var act = () => CreateImportService(db, user).PreviewAsync(batchId, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
    }

    [Fact]
    public async Task Rollback_with_unknown_data_scope_is_fail_closed()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var batchId = Guid.NewGuid();
        SeedHistory(db, batchId, TestData.Commune1Id);
        var handler = new RollbackImportCommandHandler(db, new FakeCurrentUserService
        {
            DataScope = 4,
            RegionId = TestData.Commune1Id,
        });

        var act = () => handler.Handle(new RollbackImportCommand(batchId), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>();
        db.ImportHistories.Single(h => h.Id == batchId).Status.Should().Be(1);
    }

    [Fact]
    public async Task Rollback_rejects_batch_that_is_not_completed()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var batchId = Guid.NewGuid();
        SeedHistory(db, batchId, TestData.Commune1Id, status: 2);
        var handler = new RollbackImportCommandHandler(db, new FakeCurrentUserService
        {
            DataScope = 3,
            RegionId = TestData.Commune1Id,
        });

        var act = () => handler.Handle(new RollbackImportCommand(batchId), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Completed*");
        db.ImportHistories.Single(h => h.Id == batchId).Status.Should().Be(2);
    }

    [Fact]
    public async Task Rollback_missing_batch_returns_not_found()
    {
        using var db = TestDb.Create();
        TestData.SeedData(db);
        var handler = new RollbackImportCommandHandler(db, new FakeCurrentUserService { DataScope = 1 });

        var act = () => handler.Handle(new RollbackImportCommand(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
