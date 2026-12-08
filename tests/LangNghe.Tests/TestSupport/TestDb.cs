using LangNghe.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Tests.TestSupport;

/// <summary>
/// Tạo DbContext thật (LangNgheDbContext) trên provider InMemory — thay cho DB SQL Server khi unit test.
/// Mỗi test dùng một database riêng theo Guid để tránh ảnh hưởng chéo.
/// </summary>
public static class TestDb
{
    public static LangNgheDbContext Create()
    {
        var options = new DbContextOptionsBuilder<LangNgheDbContext>()
            .UseInMemoryDatabase($"langnghe-tests-{Guid.NewGuid():N}")
            .Options;

        var context = new LangNgheDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
