using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Data;
using Xunit;

namespace Shefaa.Tests.Integration;

/// <summary>
/// Repository and constraint checks against SQLite in memory. SQLite is used here only for speed;
/// production runs on SQL Server.
/// </summary>
public class RepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ShefaaDbContext _db;

    public RepositoryTests()
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder<ShefaaDbContext>().UseSqlite(_connection).Options;
        _db = new ShefaaDbContext(options);
        _db.Database.EnsureCreated();
    }

    [Fact]
    public async Task HealthProfile_CanBeSavedAndReadBack()
    {
        _db.Users.Add(new ApplicationUser { Id = "user-1", UserName = "a@example.com", Email = "a@example.com" });
        await _db.SaveChangesAsync();

        var uow = new UnitOfWork(_db);
        await uow.Repository<HealthProfile>().AddAsync(new HealthProfile { UserId = "user-1", BloodType = "O+" });
        await uow.SaveChangesAsync();

        var saved = await uow.Repository<HealthProfile>().Query().SingleAsync(p => p.UserId == "user-1");
        Assert.Equal("O+", saved.BloodType);
    }

    [Fact]
    public async Task SecondHealthProfileForSameUser_IsRejectedByUniqueIndex()
    {
        _db.Users.Add(new ApplicationUser { Id = "user-1", UserName = "a@example.com", Email = "a@example.com" });
        _db.HealthProfiles.Add(new HealthProfile { UserId = "user-1" });
        await _db.SaveChangesAsync();

        _db.HealthProfiles.Add(new HealthProfile { UserId = "user-1" });

        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
