namespace Shefaa.Core.Enums;

/// <summary>How urgent a medicine need is (FR-022, D-05). Order matters: later means more urgent.</summary>
public enum NeedUrgency
{
    Normal,
    Urgent,
    Critical
}

/// <summary>Medicine need state (D-05).</summary>
public enum NeedStatus
{
    Active,
    Fulfilled
}