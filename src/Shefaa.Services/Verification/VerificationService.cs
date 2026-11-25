using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Constants;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Admin;
using Shefaa.Services.Audit;
using Shefaa.Services.Common;

namespace Shefaa.Services.Verification;

/// <summary>Doctor and partner document verification (BE1-09).</summary>
public interface IVerificationService
{
    Task<VerificationDocument> SubmitAsync(string userId, string fileUrl, CancellationToken ct = default);

    Task<IReadOnlyList<VerificationDocument>> ListPendingAsync(CancellationToken ct = default);

    Task DecideAsync(string adminId, int documentId, bool approve, string? rejectionReason, CancellationToken ct = default);
}

/// <inheritdoc />
public class VerificationService(
    IUnitOfWork uow,
    UserManager<ApplicationUser> users,
    IAuditService audit) : IVerificationService
{
    private IRepository<VerificationDocument> Documents => uow.Repository<VerificationDocument>();

    /// <inheritdoc />
    public async Task<VerificationDocument> SubmitAsync(string userId, string fileUrl, CancellationToken ct = default)
    {
        var hasProfile = await uow.Repository<DoctorProfile>().Query().AnyAsync(p => p.UserId == userId, ct)
            || await uow.Repository<PartnerProfile>().Query().AnyAsync(p => p.UserId == userId, ct);

        if (!hasProfile)
        {
            throw new BusinessRuleException("Create a doctor or partner profile before uploading verification documents.");
        }

        var hasPending = await Documents.Query()
            .AnyAsync(d => d.UserId == userId && d.Status == VerificationStatus.Pending, ct);

        if (hasPending)
        {
            throw new ConflictException("A verification request is already pending review.");
        }

        var document = new VerificationDocument
        {
            UserId = userId,
            FileUrl = fileUrl,
            Status = VerificationStatus.Pending,
            CreatedAt = DateTime.UtcNow,
        };

        await Documents.AddAsync(document, ct);
        await uow.SaveChangesAsync(ct);
        return document;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<VerificationDocument>> ListPendingAsync(CancellationToken ct = default)
        => await Documents.Query()
            .Where(d => d.Status == VerificationStatus.Pending)
            .OrderBy(d => d.CreatedAt)
            .ToListAsync(ct);

    /// <inheritdoc />
    public async Task DecideAsync(string adminId, int documentId, bool approve, string? rejectionReason, CancellationToken ct = default)
    {
        var document = await Documents.GetByIdAsync(documentId, ct)
            ?? throw new NotFoundException("Verification document not found.");

        if (document.Status != VerificationStatus.Pending)
        {
            throw new ConflictException("This request was already decided.");
        }

        if (!approve && string.IsNullOrWhiteSpace(rejectionReason))
        {
            throw new BusinessRuleException("A rejection reason is required.");
        }

        document.ReviewedAt = DateTime.UtcNow;

        if (approve)
        {
            await ApproveProfilesAsync(document.UserId);
            document.Status = VerificationStatus.Approved;
        }
        else
        {
            document.Status = VerificationStatus.Rejected;
            document.RejectionReason = InputSanitizer.Clean(rejectionReason);
        }

        await audit.RecordAsync(
            adminId,
            approve ? "VerificationApproved" : "VerificationRejected",
            nameof(VerificationDocument),
            documentId.ToString(),
            ct);

        await uow.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Marks the user's doctor and/or partner profile as verified and grants the matching role.
    /// Limitation: one approval verifies every profile the user has.
    /// </summary>
    private async Task ApproveProfilesAsync(string userId)
    {
        var doctor = await uow.Repository<DoctorProfile>().Query().FirstOrDefaultAsync(p => p.UserId == userId);
        var partner = await uow.Repository<PartnerProfile>().Query().FirstOrDefaultAsync(p => p.UserId == userId);

        if (doctor is null && partner is null)
        {
            throw new BusinessRuleException("This user has no doctor or partner profile to verify.");
        }

        var user = await users.FindByIdAsync(userId) ?? throw new NotFoundException("User not found.");

        if (doctor is not null)
        {
            doctor.IsVerified = true;
            await users.AddToRoleAsync(user, Roles.Doctor);
        }

        if (partner is not null)
        {
            partner.IsVerified = true;
            await users.AddToRoleAsync(user, Roles.Partner);
        }
    }
}
