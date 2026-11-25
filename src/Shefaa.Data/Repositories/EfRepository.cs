using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Interfaces;

namespace Shefaa.Data.Repositories;

/// <summary>Generic EF Core repository used by <see cref="UnitOfWork"/>.</summary>
public class EfRepository<T>(ShefaaDbContext db) : IRepository<T> where T : class, IEntity
{
    private readonly DbSet<T> _set = db.Set<T>();

    /// <inheritdoc />
    public IQueryable<T> Query() => _set.AsQueryable();

    /// <inheritdoc />
    public ValueTask<T?> GetByIdAsync(int id, CancellationToken ct = default)
        => _set.FindAsync(new object[] { id }, ct);

    /// <inheritdoc />
    public async Task AddAsync(T entity, CancellationToken ct = default)
    {
        await _set.AddAsync(entity, ct);
    }

    /// <inheritdoc />
    public void Remove(T entity) => _set.Remove(entity);
}
