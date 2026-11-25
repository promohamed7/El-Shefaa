using Shefaa.Core.Entities;

namespace Shefaa.Core.Interfaces;

/// <summary>Groups repositories behind a single save (BE1-04).</summary>
public interface IUnitOfWork
{
    /// <summary>Returns the repository for <typeparamref name="T"/>.</summary>
    IRepository<T> Repository<T>() where T : class, IEntity;

    /// <summary>Commits all staged changes in one transaction.</summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
