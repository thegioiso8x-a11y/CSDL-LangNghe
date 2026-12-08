using FluentAssertions;
using LangNghe.Application.Interfaces;
using LangNghe.Domain.Entities;
using LangNghe.Infrastructure.Persistence;
using LangNghe.Infrastructure.Persistence.Interceptors;
using LangNghe.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace LangNghe.Tests.Security;

public class AuditLogInterceptorTests
{
    /// <summary>
    /// Khóa chính của entity mới thêm chỉ có giá trị thật sau khi DB sinh ra (trong lúc SaveChanges).
    /// Fake interceptor này đóng vai trò DB: đổi khóa "tạm" thành khóa thật trước khi ghi.
    /// </summary>
    private sealed class SimulatedStoreKeyInterceptor : SaveChangesInterceptor
    {
        public const int GeneratedKey = 4321;

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            ApplyGeneratedKey(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            ApplyGeneratedKey(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        private static void ApplyGeneratedKey(DbContext? context)
        {
            var entry = context?.ChangeTracker.Entries<CraftVillage>()
                .FirstOrDefault(e => e.State == EntityState.Added);
            if (entry == null)
            {
                return;
            }

            entry.Property(v => v.Id).CurrentValue = GeneratedKey;
        }
    }

    private static LangNgheDbContext CreateDbWithInterceptors()
    {
        var options = new DbContextOptionsBuilder<LangNgheDbContext>()
            .UseInMemoryDatabase($"langnghe-audit-tests-{Guid.NewGuid():N}")
            .AddInterceptors(
                new AuditLogInterceptor(new FakeCurrentUserService(), new FakeHttpContextInfo()),
                new SimulatedStoreKeyInterceptor())
            .Options;

        var context = new LangNgheDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    [Fact]
    public async Task Added_entity_audit_log_stores_real_primary_key_instead_of_temporary_value()
    {
        using var db = CreateDbWithInterceptors();

        var village = new CraftVillage { VillageCode = "019999", Name = "Làng Audit" };
        db.CraftVillages.Add(village);

        // Mô phỏng khóa tạm âm do EF sinh trước khi DB trả về khóa thật.
        db.Entry(village).Property(v => v.Id).CurrentValue = -2147482647;

        await db.SaveChangesAsync();

        village.Id.Should().Be(SimulatedStoreKeyInterceptor.GeneratedKey);

        var auditLogs = await db.AuditLogs.AsNoTracking().ToListAsync();
        auditLogs.Should().ContainSingle("bản ghi audit bổ sung sau khi SaveChanges không được nhân đôi");

        auditLogs[0].EntityId.Should().Be(SimulatedStoreKeyInterceptor.GeneratedKey.ToString());
        auditLogs[0].EntityId.Should().NotBe("-2147482647");
    }

    private sealed class FakeHttpContextInfo : IHttpContextInfo
    {
        public string? IpAddress => "127.0.0.1";
        public string? UserAgent => "AuditLogInterceptorTests";
    }
}
