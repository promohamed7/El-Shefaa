using Shefaa.Core.Entities;
using Shefaa.Core.Interfaces;
using Shefaa.Data.Repositories;

namespace Shefaa.Data;

/// <summary>Unit of Work over <see cref="ShefaaDbContext"/>. Registered as scoped, so one request shares one save.</summary>
public class UnitOfWork(ShefaaDbContext db) : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = [];

    /// <inheritdoc />
    public IRepository<T> Repository<T>() where T : class, IEntity
    {
        if (!_repositories.TryGetValue(typeof(T), out var repository))
        {
            repository = new EfRepository<T>(db);
            _repositories[typeof(T)] = repository;
        }

        return (IRepository<T>)repository;
    }

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
