using Catering.WebApi.Data;

namespace Catering.WebApi.Repositories;

public sealed class UnitOfWork : IUnitOfWork
{
    public UnitOfWork(AppDbContext db)
    {
        Db = db;
    }

    public AppDbContext Db { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => Db.SaveChangesAsync(cancellationToken);
}
