using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;

namespace Shefaa.Data;

/// <summary>
/// EF Core context for the BE1 part of the schema (ERD v1.2). Identity tables come from the base class.
/// BE2 and BE3 add their DbSets here as they land.
/// </summary>
public class ShefaaDbContext(DbContextOptions<ShefaaDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<HealthProfile> HealthProfiles => Set<HealthProfile>();

    public DbSet<Dependent> Dependents => Set<Dependent>();

    public DbSet<DoctorProfile> DoctorProfiles => Set<DoctorProfile>();

    public DbSet<PartnerProfile> PartnerProfiles => Set<PartnerProfile>();

    public DbSet<VerificationDocument> VerificationDocuments => Set<VerificationDocument>();

    public DbSet<Review> Reviews => Set<Review>();

    public DbSet<Report> Reports => Set<Report>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // ------- BE2: medicine catalog --------
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<ActiveIngredient> ActiveIngredients => Set<ActiveIngredient>();

    public DbSet<Medicine> Medicines => Set<Medicine>();

    public DbSet<MedicineIngredient> MedicineIngredients => Set<MedicineIngredient>();

    public DbSet<BannedSubstance> BannedSubstances => Set<BannedSubstance>();

    public DbSet<EquipmentType> EquipmentTypes => Set<EquipmentType>();


    // ---- BE2: donation listings ----
    public DbSet<DonationListing> DonationListings => Set<DonationListing>();

    public DbSet<ListingImage> ListingImages => Set<ListingImage>();

    // ---- BE2: donation requests ----
    public DbSet<DonationRequest> DonationRequests => Set<DonationRequest>();

    // ---- BE2: chat ----
    public DbSet<ChatThread> ChatThreads => Set<ChatThread>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    // ---- BE2: medicine needs ----
    public DbSet<MedicineNeed> MedicineNeeds => Set<MedicineNeed>();

    // ---- BE3: consultations ----
    public DbSet<Consultation> Consultations => Set<Consultation>();

    public DbSet<ConsultationAttachment> ConsultationAttachments => Set<ConsultationAttachment>();

    public DbSet<ConsultationAnswer> ConsultationAnswers => Set<ConsultationAnswer>();

    public DbSet<AvailabilitySlot> AvailabilitySlots => Set<AvailabilitySlot>();

    // ---- BE3: notifications ----
    public DbSet<Notification> Notifications => Set<Notification>();

    // ---- BE3: blood donation ----
    public DbSet<BloodDonor> BloodDonors => Set<BloodDonor>();

    public DbSet<BloodRequest> BloodRequests => Set<BloodRequest>();

    public DbSet<BloodResponse> BloodResponses => Set<BloodResponse>();

    /// <summary>
    /// Every DateTime is stored as UTC (timestamp with time zone). Values without a kind are taken as UTC, as the API
    /// documents, and values read back are marked UTC so they are serialised with "Z".
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // Every indexed or FK user-id column is capped at 450, the same length as Identity's keys.
        b.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(200);
            e.Property(u => u.TrustScore).HasPrecision(5, 2);
            e.Property(u => u.AccountStatus).HasConversion<string>().HasMaxLength(16);
            e.ToTable(t => t.HasCheckConstraint("CK_AspNetUsers_TrustScore", "\"TrustScore\" BETWEEN 0 AND 100"));
        });

        b.Entity<HealthProfile>(e =>
        {
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.BloodType).HasMaxLength(3);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne<ApplicationUser>().WithOne().HasForeignKey<HealthProfile>(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t => t.HasCheckConstraint("CK_HealthProfiles_BloodType",
                "\"BloodType\" IS NULL OR \"BloodType\" IN ('A+','A-','B+','B-','AB+','AB-','O+','O-')"));
        });

        b.Entity<Dependent>(e =>
        {
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.Name).HasMaxLength(200);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<DoctorProfile>(e =>
        {
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.Specialty).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne<ApplicationUser>().WithOne().HasForeignKey<DoctorProfile>(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t => t.HasCheckConstraint("CK_DoctorProfiles_Experience",
                "\"ExperienceYears\" IS NULL OR \"ExperienceYears\" BETWEEN 0 AND 70"));
        });

        b.Entity<PartnerProfile>(e =>
        {
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.PartnerType).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne<ApplicationUser>().WithOne().HasForeignKey<PartnerProfile>(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_PartnerProfiles_Lat", "\"LocationLat\" IS NULL OR \"LocationLat\" BETWEEN -90 AND 90");
                t.HasCheckConstraint("CK_PartnerProfiles_Lng", "\"LocationLng\" IS NULL OR \"LocationLng\" BETWEEN -180 AND 180");
            });
        });

        b.Entity<VerificationDocument>(e =>
        {
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.FileUrl).HasMaxLength(2048).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => new { x.UserId, x.Status });
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t => t.HasCheckConstraint("CK_VerificationDocuments_Rejection",
                "\"Status\" <> 'Rejected' OR \"RejectionReason\" IS NOT NULL"));
        });

        b.Entity<Review>(e =>
        {
            e.Property(x => x.ReviewerId).HasMaxLength(450);
            e.Property(x => x.RevieweeId).HasMaxLength(450);
            e.HasIndex(x => x.RevieweeId);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewerId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.RevieweeId).OnDelete(DeleteBehavior.NoAction);
            // BE3-03: a patient rates the doctor once per consultation.
            e.HasIndex(x => x.ConsultationId).IsUnique().HasFilter("\"ConsultationId\" IS NOT NULL");
            e.HasOne<Consultation>().WithMany().HasForeignKey(x => x.ConsultationId).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "\"Rating\" BETWEEN 1 AND 5"));
        });

        b.Entity<Report>(e =>
        {
            e.Property(x => x.ReporterId).HasMaxLength(450);
            e.Property(x => x.TargetId).HasMaxLength(450);
            e.Property(x => x.TargetType).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => new { x.TargetType, x.TargetId });
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReporterId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<AuditLog>(e =>
        {
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.Action).HasMaxLength(200).IsRequired();
            e.Property(x => x.EntityType).HasMaxLength(64).IsRequired();
            e.Property(x => x.EntityId).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Timestamp);
            e.HasIndex(x => new { x.EntityType, x.EntityId });
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        });


        // ---- BE2: medicine catalog (ENT-007, 008, 009, 025, 027, 028) ----
        b.Entity<Category>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
        });

        b.Entity<ActiveIngredient>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
        });

        b.Entity<EquipmentType>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
        });

        b.Entity<Medicine>(e =>
        {
            e.Property(x => x.BrandName).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.BrandName);
            e.HasOne(x => x.Category).WithMany(c => c.Medicines)
                .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<MedicineIngredient>(e =>
        {
            e.Property(x => x.Strength).HasMaxLength(50).IsRequired();
            e.HasIndex(x => new { x.MedicineId, x.ActiveIngredientId }).IsUnique();
            e.HasOne(x => x.Medicine).WithMany(m => m.Ingredients)
                .HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.ActiveIngredient).WithMany()
                .HasForeignKey(x => x.ActiveIngredientId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<BannedSubstance>(e =>
        {
            e.HasIndex(x => x.ActiveIngredientId).IsUnique();
            e.HasOne(x => x.ActiveIngredient).WithMany()
                .HasForeignKey(x => x.ActiveIngredientId).OnDelete(DeleteBehavior.Restrict);
        });

        // ---- BE2: donation listings (ENT-010, 011) ----
        b.Entity<DonationListing>(e =>
        {
            e.Property(x => x.DonorId).HasMaxLength(450);
            e.Property(x => x.ListingType).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Condition).HasMaxLength(200).IsRequired();
            e.Property(x => x.Location).HasMaxLength(500).IsRequired();
            e.Property(x => x.District).HasMaxLength(100).IsRequired();
            e.Property(x => x.Governorate).HasMaxLength(100).IsRequired();
            e.Property(x => x.HandoverMethod).HasConversion<string>().HasMaxLength(24);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(24);
            e.Property(x => x.HandoverCode).HasMaxLength(4);
            e.HasIndex(x => x.DonorId);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.MedicineId);
            e.HasIndex(x => x.Governorate);
            e.HasIndex(x => new { x.Status, x.LocationLat, x.LocationLng });
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.DonorId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.EquipmentType).WithMany().HasForeignKey(x => x.EquipmentTypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PartnerProfile>().WithMany().HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_DonationListings_Item",
                    "(\"ListingType\" = 'Medicine' AND \"MedicineId\" IS NOT NULL AND \"EquipmentTypeId\" IS NULL) OR " +
                    "(\"ListingType\" = 'Equipment' AND \"EquipmentTypeId\" IS NOT NULL AND \"MedicineId\" IS NULL)");
                t.HasCheckConstraint("CK_DonationListings_Quantity", "\"Quantity\" > 0");
                t.HasCheckConstraint("CK_DonationListings_Lat", "\"LocationLat\" BETWEEN -90 AND 90");
                t.HasCheckConstraint("CK_DonationListings_Lng", "\"LocationLng\" BETWEEN -180 AND 180");
                // The handover code is four digits; SQLite (the tests) has no regular expressions.
                t.HasCheckConstraint("CK_DonationListings_HandoverCode",
                    Database.IsNpgsql()
                        ? "\"HandoverCode\" IS NULL OR \"HandoverCode\" ~ '^[0-9]{4}$'"
                        : "\"HandoverCode\" IS NULL OR length(\"HandoverCode\") = 4");
            });
        });

        b.Entity<ListingImage>(e =>
        {
            e.Property(x => x.FileUrl).HasMaxLength(2048).IsRequired();
            e.Property(x => x.ImageType).HasConversion<string>().HasMaxLength(16);
            e.HasOne(x => x.Listing).WithMany(l => l.Images)
                .HasForeignKey(x => x.ListingId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---- BE2: donation requests (ENT-012) ----
        b.Entity<DonationRequest>(e =>
        {
            e.Property(x => x.SeekerId).HasMaxLength(450);
            e.Property(x => x.Message).HasMaxLength(1000);
            e.Property(x => x.PrescriptionUrl).HasMaxLength(2048);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => new { x.ListingId, x.Status });
            e.HasIndex(x => new { x.SeekerId, x.Status });
            // A seeker can have only one pending request per listing.
            e.HasIndex(x => new { x.ListingId, x.SeekerId }).IsUnique().HasFilter("\"Status\" = 'Pending'");
            e.HasOne(x => x.Listing).WithMany().HasForeignKey(x => x.ListingId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SeekerId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Dependent>().WithMany().HasForeignKey(x => x.DependentId).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t => t.HasCheckConstraint("CK_DonationRequests_Quantity", "\"Quantity\" > 0"));
        });

        // ---- BE2: chat thread (ENT-016) ----
        b.Entity<ChatThread>(e =>
        {
            e.HasIndex(x => x.DonationRequestId).IsUnique().HasFilter("\"DonationRequestId\" IS NOT NULL");
            e.HasIndex(x => x.ConsultationId).IsUnique().HasFilter("\"ConsultationId\" IS NOT NULL");
            e.HasOne(x => x.DonationRequest).WithMany().HasForeignKey(x => x.DonationRequestId).OnDelete(DeleteBehavior.Restrict);
            // BE3-05: the foreign key BE2 left for the consultation table.
            e.HasOne(x => x.Consultation).WithMany().HasForeignKey(x => x.ConsultationId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_ChatThreads_Owner",
                "(\"DonationRequestId\" IS NOT NULL AND \"ConsultationId\" IS NULL) OR (\"DonationRequestId\" IS NULL AND \"ConsultationId\" IS NOT NULL)"));
        });

        // ---- BE2: chat message (ENT-017) ----
        b.Entity<ChatMessage>(e =>
        {
            e.Property(x => x.SenderId).HasMaxLength(450);
            e.Property(x => x.Content).HasMaxLength(2000).IsRequired();
            e.HasIndex(x => new { x.ThreadId, x.Id });
            e.HasOne(x => x.Thread).WithMany().HasForeignKey(x => x.ThreadId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.NoAction);
        });

        // ---- BE2: medicine needs (ENT-013) ----
        b.Entity<MedicineNeed>(e =>
        {
            e.Property(x => x.SeekerId).HasMaxLength(450);
            e.Property(x => x.Urgency).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Governorate).HasMaxLength(100).IsRequired();
            e.HasIndex(x => new { x.MedicineId, x.Status });
            e.HasIndex(x => new { x.SeekerId, x.Status });
            // One active need per seeker and medicine.
            e.HasIndex(x => new { x.SeekerId, x.MedicineId }).IsUnique().HasFilter("\"Status\" = 'Active'");
            e.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SeekerId).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_MedicineNeeds_Location",
                    "(\"LocationLat\" IS NULL AND \"LocationLng\" IS NULL) OR (\"LocationLat\" IS NOT NULL AND \"LocationLng\" IS NOT NULL)");
                t.HasCheckConstraint("CK_MedicineNeeds_Lat", "\"LocationLat\" IS NULL OR \"LocationLat\" BETWEEN -90 AND 90");
                t.HasCheckConstraint("CK_MedicineNeeds_Lng", "\"LocationLng\" IS NULL OR \"LocationLng\" BETWEEN -180 AND 180");
                t.HasCheckConstraint("CK_MedicineNeeds_Radius", "\"RadiusKm\" IS NULL OR (\"LocationLat\" IS NOT NULL AND \"RadiusKm\" BETWEEN 1 AND 500)");
            });
        });

        // ---- BE3: consultations ----
        b.Entity<Consultation>(e =>
        {
            e.Property(x => x.PatientId).HasMaxLength(450);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Specialty).HasMaxLength(100).IsRequired();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Symptoms).HasMaxLength(4000).IsRequired();
            e.Property(x => x.Summary).HasMaxLength(4000);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => new { x.PatientId, x.Status });
            // The doctor queue reads open questions by specialty, oldest first.
            e.HasIndex(x => new { x.Specialty, x.Status, x.CreatedAt });
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Dependent>().WithMany().HasForeignKey(x => x.DependentId).OnDelete(DeleteBehavior.NoAction);
            // Concurrency token, so two doctors cannot take the same question at once (BE3-03).
            e.Property(x => x.DoctorId).HasMaxLength(450).IsConcurrencyToken();
            e.HasIndex(x => new { x.DoctorId, x.Status });
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction);
            // BE3-04: one active session per slot (SlotId is cleared when a session is cancelled).
            e.HasIndex(x => x.SlotId).IsUnique().HasFilter("\"SlotId\" IS NOT NULL");
            e.HasOne<AvailabilitySlot>().WithMany().HasForeignKey(x => x.SlotId).OnDelete(DeleteBehavior.NoAction);
        });

        // ---- BE3-04: availability slots and booked sessions ----
        b.Entity<AvailabilitySlot>(e =>
        {
            e.Property(x => x.DoctorId).HasMaxLength(450);
            e.Property(x => x.IsBooked).IsConcurrencyToken();
            e.HasIndex(x => new { x.DoctorId, x.StartsAt });
            e.HasIndex(x => new { x.IsBooked, x.StartsAt });
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t => t.HasCheckConstraint("CK_AvailabilitySlots_Times", "\"EndsAt\" > \"StartsAt\""));
        });

        b.Entity<ConsultationAnswer>(e =>
        {
            e.Property(x => x.DoctorId).HasMaxLength(450);
            e.Property(x => x.Content).HasMaxLength(4000).IsRequired();
            e.HasOne(x => x.Consultation).WithMany(c => c.Answers)
                .HasForeignKey(x => x.ConsultationId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<ConsultationAttachment>(e =>
        {
            e.Property(x => x.FileKey).HasMaxLength(500).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
            e.HasOne(x => x.Consultation).WithMany(c => c.Attachments)
                .HasForeignKey(x => x.ConsultationId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---- BE3: notifications ----
        b.Entity<Notification>(e =>
        {
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Body).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Link).HasMaxLength(300);
            // The list and the unread badge read by user, newest first.
            e.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt });
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---- BE3-06: blood donation ----
        const string bloodTypes = "('A+','A-','B+','B-','AB+','AB-','O+','O-')";

        b.Entity<BloodDonor>(e =>
        {
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.BloodType).HasMaxLength(3).IsRequired();
            e.Property(x => x.Governorate).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.UserId).IsUnique();
            // Matching filters available donors by type, then by a location box.
            e.HasIndex(x => new { x.IsAvailable, x.BloodType, x.LocationLat, x.LocationLng });
            e.HasOne<ApplicationUser>().WithOne().HasForeignKey<BloodDonor>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_BloodDonors_BloodType", "\"BloodType\" IN " + bloodTypes);
                t.HasCheckConstraint("CK_BloodDonors_Lat", "\"LocationLat\" BETWEEN -90 AND 90");
                t.HasCheckConstraint("CK_BloodDonors_Lng", "\"LocationLng\" BETWEEN -180 AND 180");
            });
        });

        b.Entity<BloodRequest>(e =>
        {
            e.Property(x => x.RequesterId).HasMaxLength(450);
            e.Property(x => x.BloodType).HasMaxLength(3).IsRequired();
            e.Property(x => x.HospitalName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Governorate).HasMaxLength(100).IsRequired();
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.Urgency).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => new { x.RequesterId, x.Status });
            e.HasIndex(x => new { x.Status, x.BloodType });
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.RequesterId).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_BloodRequests_BloodType", "\"BloodType\" IN " + bloodTypes);
                t.HasCheckConstraint("CK_BloodRequests_Units", "\"Units\" BETWEEN 1 AND 20");
                t.HasCheckConstraint("CK_BloodRequests_Radius", "\"RadiusKm\" BETWEEN 1 AND 200");
                t.HasCheckConstraint("CK_BloodRequests_Lat", "\"LocationLat\" BETWEEN -90 AND 90");
                t.HasCheckConstraint("CK_BloodRequests_Lng", "\"LocationLng\" BETWEEN -180 AND 180");
            });
        });

        b.Entity<BloodResponse>(e =>
        {
            e.Property(x => x.DonorUserId).HasMaxLength(450);
            e.Property(x => x.Message).HasMaxLength(500);
            // A donor answers a request once.
            e.HasIndex(x => new { x.BloodRequestId, x.DonorUserId }).IsUnique();
            e.HasOne(x => x.BloodRequest).WithMany(r => r.Responses)
                .HasForeignKey(x => x.BloodRequestId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.DonorUserId).OnDelete(DeleteBehavior.NoAction);
        });
    }
}

/// <summary>Writes DateTime values as they are (the services use UTC) and reads them back with Kind = Utc.</summary>
internal sealed class UtcDateTimeConverter() : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
    v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : DateTime.SpecifyKind(v, DateTimeKind.Utc),
    v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
