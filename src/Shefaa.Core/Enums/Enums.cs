namespace Shefaa.Core.Enums;

/// <summary>Account standing (FR-047, D-05).</summary>
public enum AccountStatus
{
    Active,
    Warned,
    Suspended,
    Blocked
}

/// <summary>Verification review state (FR-004).</summary>
public enum VerificationStatus
{
    Pending,
    Approved,
    Rejected
}

/// <summary>Partner type (S1 §1.1).</summary>
public enum PartnerType
{
    Pharmacy,
    Charity,
    Clinic
}

/// <summary>Report decision state (FR-045, D-05).</summary>
public enum ReportStatus
{
    Open,
    Upheld,
    Dismissed
}

/// <summary>What a report points at (FR-006, FR-045).</summary>
public enum ReportTargetType
{
    User,
    Listing,
    Question,
    Message
}
