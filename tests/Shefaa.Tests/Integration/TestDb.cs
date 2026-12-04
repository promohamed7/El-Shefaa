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
using Microsoft.Extensions.Logging.Abstractions;
using Shefaa.Services.Blood;
using Shefaa.Services.Consultations;
using Shefaa.Services.Contracts;
using Shefaa.Services.Jobs;
using Shefaa.Services.Moderation;
using Shefaa.Services.Notifications;
using Shefaa.Services.Shortages;

namespace Shefaa.Tests.Integration;

/// <summary>The real model on SQLite, minus the SQL Server checks SQLite cannot evaluate the same way.</summary>
internal sealed class TestDbContext(DbContextOptions<ShefaaDbContext> options) : ShefaaDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // SQLite's LIKE has no [0-9] character classes, so the handover-code check cannot run here.
        b.Entity<DonationListing>().Metadata.RemoveCheckConstraint("CK_DonationListings_HandoverCode");

        // SQLite stores decimal as TEXT, so "75.00" BETWEEN 0 AND 100 compares as text and fails. PostgreSQL is fine.
        b.Entity<ApplicationUser>().Metadata.RemoveCheckConstraint("CK_AspNetUsers_TrustScore");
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
        Users.FindByIdAsync(Arg.Any<string>()).Returns(ci => Db.Users.FindAsync(ci.Arg<string>()).AsTask());
        Users.UpdateAsync(Arg.Any<ApplicationUser>()).Returns(async ci =>
        {
            await Db.SaveChangesAsync();
            return IdentityResult.Success;
        });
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

    // ---- BE3: care and notifications ----

    /// <summary>Every notification the services sent, in order, captured instead of being delivered.</summary>
    public List<NotificationMessage> Sent { get; } = [];

    /// <summary>The real notification service (saves rows); delivery goes to <see cref="Sent"/>.</summary>
    public NotificationService Notifications()
    {
        var dispatcher = Substitute.For<INotificationDispatcher>();
        dispatcher.DispatchAsync(Arg.Do<NotificationMessage>(Sent.Add), Arg.Any<NotificationDto>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        return new NotificationService(Uow, dispatcher, Clock, NullLogger<NotificationService>.Instance);
    }

    public ConsultationService Consultations(IFileStorage? storage = null) =>
        new(Uow, storage ?? Substitute.For<IFileStorage>(), Users, new TrustScoreService(Uow, Users), Clock);

    public DoctorService Doctors() => new(Uow, Users, Notifications(), Clock);

    public SessionService Sessions() => new(Uow, Users, Notifications(), Clock);

    public BloodService Blood(BloodOptions? options = null) => new(Uow, Users, Notifications(), options ?? new BloodOptions(), Clock);

    public MaintenanceJobs Jobs(JobOptions? options = null) =>
        new(Uow, Needs(), Notifications(), options ?? new JobOptions(), Clock, NullLogger<MaintenanceJobs>.Instance);

    public ShortageService Shortages() => new(Uow, Clock);

    /// <summary>Adds a user with a doctor profile (verified unless told otherwise).</summary>
    public async Task AddDoctorAsync(string id, string specialty = "Cardiology", bool verified = true)
    {
        await AddUserAsync(id, "Dr " + id);
        Db.DoctorProfiles.Add(new DoctorProfile { UserId = id, Specialty = specialty, IsVerified = verified });
        await Db.SaveChangesAsync();
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}