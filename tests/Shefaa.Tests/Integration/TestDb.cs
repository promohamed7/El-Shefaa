using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Data;
using Shefaa.Data.Seed;
using Shefaa.Services.Catalog;
using Shefaa.Services.Chat;
using Shefaa.Services.Handovers;
using Shefaa.Services.Listings.Handover;
using Shefaa.Services.Needs;
using Shefaa.Services.Requests;

namespace Shefaa.Tests.Integration;

/// <summary>The real model on SQLite, minus the one SQL Server check that SQLite's LIKE cannot run.</summary>
internal sealed class TestDbContext(DbContextOptions<ShefaaDbContext> options) : ShefaaDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // SQLite's LIKE has no [0-9] character classes, so the handover-code check cannot run here.
        b.Entity<DonationListing>().Metadata.RemoveCheckConstraint("CK_DonationListings_HandoverCode");
    }
}

/// <summary>A clock the tests can move forward.</summary>
internal sealed class MutableTimeProvider(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}

/// <summary>A fresh in-memory database with the real services on top, for one test class instance.</summary>
internal sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public ShefaaDbContext Db { get; }

    public UnitOfWork Uow { get; }

    public UserManager<ApplicationUser> Users { get; }

    public MutableTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero));

    public TestDb()
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder<ShefaaDbContext>().UseSqlite(_connection).Options;
        Db = new TestDbContext(options);
        Db.Database.EnsureCreated();
        Uow = new UnitOfWork(Db);

        Users = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null, null, null, null, null, null, null, null);
        Users.Users.Returns(Db.Users);
    }

    public void SeedCatalog() => CatalogSeeder.SeedAsync(Db).GetAwaiter().GetResult();

    /// <summary>Forgets what the context has loaded, so the next read comes from the database.</summary>
    public void Fresh() => Db.ChangeTracker.Clear();

    public async Task AddUserAsync(string id, string name)
    {
        Db.Users.Add(new ApplicationUser { Id = id, UserName = $"{id}@example.com", Email = $"{id}@example.com", FullName = name });
        await Db.SaveChangesAsync();
    }

    public Task<int> MedicineIdAsync(string brand) =>
        Db.Medicines.Where(m => m.BrandName == brand).Select(m => m.Id).SingleAsync();

    public async Task<DonationListing> AddListingAsync(
        string donorId,
        string brand = "Panadol",
        HandoverMethod handover = HandoverMethod.Pickup,
        ListingStatus status = ListingStatus.Available,
        int images = 2,
        int? partnerId = null,
        int quantity = 1)
    {
        var listing = new DonationListing
        {
            DonorId = donorId,
            ListingType = ListingType.Medicine,
            MedicineId = await MedicineIdAsync(brand),
            Quantity = quantity,
            ExpiryDate = new DateOnly(2027, 12, 31),
            Condition = "Sealed",
            Location = "12 Test Street",
            LocationLat = 31.2,
            LocationLng = 29.9,
            District = "Smouha",
            Governorate = "Alexandria",
            HandoverMethod = handover,
            PartnerId = partnerId,
            Status = status,
            CreatedAt = Clock.GetUtcNow().UtcDateTime,
        };

        for (var i = 0; i < images; i++)
        {
            listing.Images.Add(new ListingImage
            {
                FileUrl = $"/api/files/{i}.jpg",
                ImageType = i == 0 ? ListingImageType.Pack : ListingImageType.ExpiryLabel,
            });
        }

        Db.DonationListings.Add(listing);
        await Db.SaveChangesAsync();
        return listing;
    }

    public async Task<PartnerProfile> AddPharmacyAsync(string userId)
    {
        var pharmacy = new PartnerProfile
        {
            UserId = userId,
            PartnerType = PartnerType.Pharmacy,
            Name = "Test Pharmacy",
            LocationLat = 31.3,
            LocationLng = 30.0,
            IsVerified = true,
        };
        Db.PartnerProfiles.Add(pharmacy);
        await Db.SaveChangesAsync();
        return pharmacy;
    }

    public CatalogService Catalog() => new(Uow);

    public RequestService Requests(RequestOptions? options = null, IFileStorage? storage = null) => new(
        Uow,
        Users,
        storage ?? Substitute.For<IFileStorage>(),
        new HandoverStrategyFactory([new InPersonHandover(), new PickupHandover(), new PartnerPharmacyHandover()]),
        options ?? new RequestOptions(),
        Clock);

    public HandoverService Handovers() => new(Uow, Users);

    public ChatService Chat() => new(Uow, Users, Clock);

    public NeedService Needs(NeedOptions? options = null) => new(Uow, options ?? new NeedOptions(), Clock);

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}