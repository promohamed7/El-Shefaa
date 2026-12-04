using Shefaa.Core.Entities;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Moderation;
using Xunit;

namespace Shefaa.Tests.Integration;

/// <summary>BE1-13 with BE3-03: general ratings and consultation ratings do not block each other.</summary>
public class ReviewIntegrationTests : IDisposable
{
    private readonly TestDb _t = new();

    private ReviewService Reviews() => new(_t.Uow, new TrustScoreService(_t.Uow, _t.Users));

    [Fact]
    public async Task GeneralRating_AllowedOnce_EvenAfterConsultationRating()
    {
        await _t.AddUserAsync("patient", "Patient");
        await _t.AddDoctorAsync("doc");
        var id = (await _t.Consultations().CreateAsync("patient",
            new CreateConsultationRequest("Cardiology", "Question", "Arm pain", false, null, true))).Consultation.Id;
        await _t.Doctors().AnswerAsync("doc", id, "Answer");
        await _t.Consultations().RateDoctorAsync("patient", id, 5);

        await Reviews().AddAsync("patient", new ReviewRequest("doc", 4));
        await Assert.ThrowsAsync<ConflictException>(() => Reviews().AddAsync("patient", new ReviewRequest("doc", 3)));

        _t.Fresh();
        Assert.Equal(2, _t.Db.Set<Review>().Count(r => r.RevieweeId == "doc"));
        Assert.Equal(87.5m, (await _t.Db.Users.FindAsync("doc"))!.TrustScore);   // ratings 5 and 4
    }

    public void Dispose() => _t.Dispose();
}
