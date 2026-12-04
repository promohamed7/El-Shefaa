namespace Shefaa.Core.Entities;

/// <summary>ConsultationAttachment: a private file (photo or PDF of a test result) on a consultation (BE3-01).</summary>
public class ConsultationAttachment : IEntity
{
    public int Id { get; set; }

    public int ConsultationId { get; set; }

    public Consultation? Consultation { get; set; }

    /// <summary>Private storage key (<c>IFileStorage.SavePrivateAsync</c>). Never served from /api/files.</summary>
    public string FileKey { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; }
}
