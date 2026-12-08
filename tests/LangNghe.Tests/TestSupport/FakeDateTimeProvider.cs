using LangNghe.Domain.Interfaces;

namespace LangNghe.Tests.TestSupport;

public sealed class FakeDateTimeProvider : IDateTimeProvider
{
    public static readonly DateTime FixedUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public DateTime UtcNow => FixedUtc;
    public DateTime Now => FixedUtc;
}
