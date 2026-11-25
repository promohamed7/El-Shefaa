namespace Shefaa.Core.Entities;

/// <summary>An entity with an integer surrogate key (ERD "Proposed" Id columns).</summary>
public interface IEntity
{
    int Id { get; set; }
}
