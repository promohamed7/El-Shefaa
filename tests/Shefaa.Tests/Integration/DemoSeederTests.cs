using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shefaa.Core.Interfaces;
using Shefaa.Core.Enums;
using Shefaa.Core.Entities;
using Shefaa.Data;
using Shefaa.Data.Seed;
using Xunit;

namespace Shefaa.Tests.Integration;

/// <summary>The demo data seeds on a clean database, only once, and every verified doctor ends up rated.</summary>
public class DemoSeederTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private ServiceProvider _services = null!;
    private AsyncServiceScope _scope;

    private readonly IFileStorage _files = Substitute.For<IFileStorage>();

    private ShefaaDbContext Db => _scope.ServiceProvider.GetRequiredService<ShefaaDbContext>();

    private UserManager<ApplicationUser> Users => _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ShefaaDbContext>().UseSqlite(_connection).Options;
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<ShefaaDbContext>(_ => new TestDbContext(options));
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<ShefaaDbContext>();
        _services = services.BuildServiceProvider();
        _scope = _services.CreateAsyncScope();

        await Db.Database.EnsureCreatedAsync();
        await IdentitySeeder.SeedAsync(
            _scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>(), Users, "admin@test.local", "Admin#12345");
        await CatalogSeeder.SeedAsync(Db);
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Seeds_once_with_rated_doctors_and_open_admin_work()
    {
        _files.SaveAsync(Arg.Any<Stream>(), ".svg", Arg.Any<CancellationToken>()).Returns(c => $"/api/files/{Guid.NewGuid():N}.svg");
        await DemoSeeder.SeedAsync(Db, Users, _files, "Demo#12345");
        var userCount = await Db.Users.CountAsync();
        var listingCount = await Db.DonationListings.CountAsync();

        await DemoSeeder.SeedAsync(Db, Users, _files, "Demo#12345");

        Assert.Equal(userCount, await Db.Users.CountAsync());
        Assert.Equal(listingCount, await Db.DonationListings.CountAsync());
        Assert.True(listingCount > 50);

        // Search hides a medicine without its two photos, so every seeded medicine must have both.
        var medicinesMissingPhotos = await Db.DonationListings
            .Where(l => l.ListingType == ListingType.Medicine)
            .CountAsync(l => !l.Images.Any(i => i.ImageType == ListingImageType.Pack) || !l.Images.Any(i => i.ImageType == ListingImageType.ExpiryLabel));
        Assert.Equal(0, medicinesMissingPhotos);

        // Data seeded before the photos existed gets them on the next start.
        Db.ListingImages.RemoveRange(Db.ListingImages);
        await Db.SaveChangesAsync();
        await DemoSeeder.SeedAsync(Db, Users, _files, "Demo#12345");
        Assert.Equal(0, await Db.DonationListings.CountAsync(l => l.ListingType == ListingType.Medicine && l.Images.Count != 2));

        var verified = await Db.DoctorProfiles.Where(p => p.IsVerified).Select(p => p.UserId).ToListAsync();
        var rated = await Db.Reviews.Where(r => r.ConsultationId != null).Select(r => r.RevieweeId).Distinct().ToListAsync();
        Assert.All(verified, id => Assert.Contains(id, rated));

        Assert.True(await Db.Reports.AnyAsync(r => r.Status == ReportStatus.Open));
        Assert.True(await Db.VerificationDocuments.AnyAsync(d => d.Status == VerificationStatus.Pending));

        var demo = await Users.FindByEmailAsync("donor@demo.wasla.inbyte.dev");
        Assert.NotNull(demo);
        Assert.True(await Users.CheckPasswordAsync(demo, "Demo#12345"));
    }
}
