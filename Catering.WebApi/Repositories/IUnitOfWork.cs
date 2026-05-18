using Catering.WebApi.Data;

namespace Catering.WebApi.Repositories;

/// <summary>
/// Placeholder abstraction for upcoming transactional repository patterns.
/// </summary>
public interface IUnitOfWork
{
    AppDbContext Db { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
