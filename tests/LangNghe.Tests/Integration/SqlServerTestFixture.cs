using System.Globalization;
using LangNghe.Application.Features.Aggregation.Interfaces;
using LangNghe.Application.Features.Aggregation.Queries;
using LangNghe.Application.Interfaces;
using LangNghe.Domain.Entities;
using LangNghe.Infrastructure.Persistence;
using LangNghe.Infrastructure.Persistence.Interceptors;
using LangNghe.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LangNghe.Tests.Integration;

/// <summary>
/// [Fact] chỉ chạy khi biến môi trường LANGNGHE_TEST_DB có connection string SQL Server.
/// Khi không cấu hình, test được đánh dấu Skip để `dotnet test` thường không fail.
/// </summary>
public sealed class IntegrationFactAttribute : FactAttribute
{
    public IntegrationFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(SqlServerTestFixture.EnvironmentConnectionString))
            Skip = "Chưa cấu hình LANGNGHE_TEST_DB — bỏ qua integration test SQL Server.";
    }
}

/// <summary>Gom toàn bộ integration test vào một collection để chạy tuần tự (tránh tranh chấp dữ liệu).</summary>
[CollectionDefinition(Name)]
public class SqlServerIntegrationCollection : ICollectionFixture<SqlServerTestFixture>
{
    public const string Name = "SqlServerIntegration";
}

/// <summary>
/// Fixture dùng chung: đọc LANGNGHE_TEST_DB, kiểm tra kết nối và bảo đảm có cấu hình template import.
/// KHÔNG tự tạo schema — DB test phải được provision từ SQL/CSDL_LangNghe_Schema_Latest.sql.
/// </summary>
public sealed class SqlServerTestFixture : IAsyncLifetime
{
    public static string? EnvironmentConnectionString =>
        Environment.GetEnvironmentVariable("LANGNGHE_TEST_DB");

    /// <summary>Connection string của DB test (null nếu chưa cấu hình).</summary>
    public string? ConnectionString { get; } = EnvironmentConnectionString;

    public bool IsAvailable => !string.IsNullOrWhiteSpace(ConnectionString);

    public Task InitializeAsync()
    {
        if (!IsAvailable)
            return Task.CompletedTask;

        using var db = CreateContext();
        if (!db.Database.CanConnect())
            throw new InvalidOperationException(
                "LANGNGHE_TEST_DB đã cấu hình nhưng không kết nối được. Kiểm tra connection string và quyền truy cập SQL Server.");

        EnsureTemplateConfigs(db);
        return Task.CompletedTask;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Tạo DbContext trỏ tới DB test; có thể gắn interceptor audit/auditable theo user hiện tại.</summary>
    public LangNgheDbContext CreateContext(FakeCurrentUserService? user = null, bool enableAudit = false)
    {
        if (!IsAvailable)
            throw new InvalidOperationException("LANGNGHE_TEST_DB chưa được cấu hình.");

        var builder = new DbContextOptionsBuilder<LangNgheDbContext>()
            .UseSqlServer(ConnectionString);

        if (enableAudit && user != null)
        {
            builder.AddInterceptors(new AuditableEntityInterceptor(user));
            builder.AddInterceptors(new AuditLogInterceptor(user, NullHttpContextInfo.Instance));
        }

        return new LangNgheDbContext(builder.Options);
    }

    private static void EnsureTemplateConfigs(LangNgheDbContext db)
    {
        var definitions = new (string Template, string Field, string Header, string Type, bool Required)[]
        {
            ("V1_MINIMAL", "VillageCode", "Ma lang nghe", "string", true),
            ("V1_MINIMAL", "Name", "Ten lang nghe", "string", true),
            ("V1_MINIMAL", "RegionId", "Ma xa", "int", true),
            ("V1_MINIMAL", "RecognitionDate", "Ngay cong nhan", "datetime", true),
            ("V1_MINIMAL", "RecognitionDecision", "Quyet dinh", "string", true),
            ("V1_MINIMAL", "ClassificationId", "Phan loai", "int", true),
            ("V1_MINIMAL", "VillageTypeId", "Loai hinh", "int", true),
            ("V1_MINIMAL", "IndustryGroupId", "Nhom nganh", "int", true),
            ("V1_MINIMAL", "Address", "Dia chi", "string", false),
            ("V1_MINIMAL", "NeedRestoration", "Can phuc hoi", "bool", false),
            ("V1_MINIMAL", "Status", "Trang thai", "int", false),
            ("V1_MINIMAL", "OutputUnitId", "Don vi tinh", "int", false),
            ("V1_MINIMAL", "ExportCategoryId", "Nhom mat hang xuat", "int", false),
            ("MONTHLY", "VillageCode", "Ma lang nghe", "string", true),
            ("MONTHLY", "ReportPeriod", "Ky bao cao", "string", true),
            ("MONTHLY", "Revenue", "Doanh thu", "decimal", true),
            ("MONTHLY", "TotalLabor", "Tong lao dong", "int", true),
            ("MONTHLY", "HouseholdCount", "So ho", "int", true),
            ("MONTHLY", "Output", "San luong", "decimal", false),
            ("MONTHLY", "GrowthRate", "Ty le tang truong", "decimal", false),
        };

        var existing = db.ImportTemplateConfigs
            .AsNoTracking()
            .Select(x => new { x.TemplateCode, x.FieldName })
            .ToList()
            .Select(x => (x.TemplateCode, x.FieldName))
            .ToHashSet();

        var order = 0;
        foreach (var def in definitions)
        {
            order++;
            if (existing.Contains((def.Template, def.Field)))
                continue;

            db.ImportTemplateConfigs.Add(new ImportTemplateConfig
            {
                TemplateCode = def.Template,
                FieldName = def.Field,
                ExcelColumnHeader = def.Header,
                FieldOrder = order,
                DataType = def.Type,
                IsRequired = def.Required,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
            });
        }

        db.SaveChanges();
    }

    /// <summary>Mã duy nhất cho dữ liệu test (tránh trùng unique index trên DB dùng chung).</summary>
    public static string UniqueCode(string prefix, int length = 8)
        => prefix + Guid.NewGuid().ToString("N")[..length];
}

/// <summary>Base cho test tích hợp: mở transaction và rollback sau mỗi test để không để lại dữ liệu.</summary>
public abstract class SqlServerIntegrationTestBase : IAsyncLifetime
{
    private IDbContextTransaction? _transaction;

    protected SqlServerTestFixture Fixture { get; }

    /// <summary>User "hiện tại" mà handler/interceptor đọc — đổi UserId/DataScope/RegionId theo từng bước.</summary>
    protected FakeCurrentUserService Actor { get; } = new() { UserId = 0, DataScope = 1 };

    protected LangNgheDbContext Db { get; private set; } = null!;

    protected SqlServerIntegrationTestBase(SqlServerTestFixture fixture)
    {
        Fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        if (!Fixture.IsAvailable)
            return;

        Db = Fixture.CreateContext(Actor, enableAudit: true);
        _transaction = await Db.Database.BeginTransactionAsync();
    }

    public async Task DisposeAsync()
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }

        if (Db != null)
            await Db.DisposeAsync();
    }

    // Dải mã 990001..990099: 6 chữ số thuần, thỏa CK_Villages_Code (5–10 ký tự số)
    // và không trùng mã tỉnh thật (dải 99 do test sở hữu).
    private const int VillageCodeBase = 990001;
    private const int VillageCodeRange = 99;
    private static int _villageCodeCounter = -1;

    /// <summary>
    /// Sinh mã làng nghề test: 6 chữ số thuần trong dải 990001..990099.
    /// Dùng counter tuần tự (thread-safe) để mỗi test nhận mã khác nhau, tránh trùng unique index.
    /// </summary>
    protected static string NewVillageCode()
    {
        var index = Interlocked.Increment(ref _villageCodeCounter) % VillageCodeRange;
        return (VillageCodeBase + index).ToString("D6", CultureInfo.InvariantCulture);
    }
}

internal sealed class NullHttpContextInfo : IHttpContextInfo
{
    public static readonly NullHttpContextInfo Instance = new();
    public string? IpAddress => null;
    public string? UserAgent => null;
}

internal sealed class StubDashboardCacheService : IDashboardCacheService
{
    public Task<DashboardMetricsDto?> GetAsync(string period, byte periodType, int regionId, CancellationToken ct)
        => Task.FromResult<DashboardMetricsDto?>(null);

    public Task SetAsync(string period, byte periodType, int regionId, DashboardMetricsDto data, CancellationToken ct)
        => Task.CompletedTask;

    public void Invalidate(string period, byte periodType, int regionId)
    {
    }

    public void InvalidateAll()
    {
    }
}
