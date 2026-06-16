namespace OrderHub.Domain;

public interface ISchoolRepository
{
    Task<bool> ExistsAsync(Guid schoolId, CancellationToken ct = default);
    Task<SchoolTier> GetTierAsync(Guid schoolId, CancellationToken ct = default);
}
