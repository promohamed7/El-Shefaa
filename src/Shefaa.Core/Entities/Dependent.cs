namespace Shefaa.Core.Entities;

/// <summary>ENT-003 Dependent: a person a user requests or consults for, e.g. an elderly parent (FR-008).</summary>
public class Dependent : IEntity
{
    public int Id { get; set; }

    /// <summary>Guardian user (ApplicationUser.Id).</summary>
    public string UserId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
}
