using Shefaa.Core.Entities;

namespace Shefaa.Core.Interfaces;

/// <summary>Generic persistence abstraction for entities with an integer key.</summary>
public interface IRepository<T> where T : class, IEntity
{
    /// <summary>Queryable view of the set. Use for filtering and projection.</summary>
    IQueryable<T> Query();

    /// <summary>Finds an entity by primary key, or null when it does not exist.</summary>
    ValueTask<T?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Stages a new entity. Nothing is written until <see cref="IUnitOfWork.SaveChangesAsync"/>.</summary>
    Task AddAsync(T entity, CancellationToken ct = default);

    /// <summary>Stages a deletion.</summary>
    void Remove(T entity);
}
