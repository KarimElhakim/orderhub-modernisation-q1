using OrderHub.Domain;

namespace OrderHub.Infrastructure;

public class FakeSchoolRepository : ISchoolRepository
{
    private readonly Dictionary<Guid, SchoolTier> _schools = new();

    public void AddSchool(Guid id, SchoolTier tier)
        => _schools[id] = tier;

    public Task<bool> ExistsAsync(Guid schoolId, CancellationToken ct = default)
        => Task.FromResult(_schools.ContainsKey(schoolId));

    public Task<SchoolTier> GetTierAsync(Guid schoolId, CancellationToken ct = default)
        => Task.FromResult(_schools.GetValueOrDefault(schoolId, SchoolTier.None));
}
