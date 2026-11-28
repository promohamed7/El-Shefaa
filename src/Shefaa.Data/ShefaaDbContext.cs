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

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // SQL Server cannot index nvarchar(max), so every indexed or FK user-id column is capped at 450 (same as Identity).
        b.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(200);
            e.Property(u => u.TrustScore).HasPrecision(5, 2);
            e.Property(u => u.AccountStatus).HasConversion<string>().HasMaxLength(16);
            e.ToTable(t => t.HasCheckConstraint("CK_AspNetUsers_TrustScore", "[TrustScore] BETWEEN 0 AND 100"));
        });

        b.Entity<HealthProfile>(e =>
        {
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.BloodType).HasMaxLength(3);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne<ApplicationUser>().WithOne().HasForeignKey<HealthProfile>(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t => t.HasCheckConstraint("CK_HealthProfiles_BloodType",
                "[BloodType] IS NULL OR [BloodType] IN ('A+','A-','B+','B-','AB+','AB-','O+','O-')"));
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
                "[ExperienceYears] IS NULL OR [ExperienceYears] BETWEEN 0 AND 70"));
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
                t.HasCheckConstraint("CK_PartnerProfiles_Lat", "[LocationLat] IS NULL OR [LocationLat] BETWEEN -90 AND 90");
                t.HasCheckConstraint("CK_PartnerProfiles_Lng", "[LocationLng] IS NULL OR [LocationLng] BETWEEN -180 AND 180");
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
                "[Status] <> 'Rejected' OR [RejectionReason] IS NOT NULL"));
        });

        b.Entity<Review>(e =>
        {
            e.Property(x => x.ReviewerId).HasMaxLength(450);
            e.Property(x => x.RevieweeId).HasMaxLength(450);
            e.HasIndex(x => x.RevieweeId);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewerId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.RevieweeId).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5"));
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
    }
}
