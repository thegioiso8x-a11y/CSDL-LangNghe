using LangNghe.Domain.Interfaces;

namespace LangNghe.Tests.TestSupport;

public sealed class FakeCurrentUserService : ICurrentUserService
{
    public int? UserId { get; set; } = 1;
    public string? Username { get; set; } = "tester";
    public int? DataScope { get; set; }
    public int? RegionId { get; set; }
    public int? LevelType { get; set; }
    public IEnumerable<string> Permissions { get; set; } = Array.Empty<string>();
}
