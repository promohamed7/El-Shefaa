using Xunit;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Tests.Integration;

/// <summary>BE3-01, BE3-03: questions, the doctor queue, answers and ratings on a real database.</summary>
public class ConsultationIntegrationTests : IDisposable
{
    private readonly TestDb _t = new();

    public ConsultationIntegrationTests()
    {
        _t.AddUserAsync("patient", "Patient").GetAwaiter().GetResult();
        _t.AddDoctorAsync("doc").GetAwaiter().GetResult();
        _t.AddDoctorAsync("doc2").GetAwaiter().GetResult();
    }

    private static CreateConsultationRequest Question(
        string symptoms = "Pain in my left arm after exercise", bool anonymous = false, bool accept = true) =>
        new("cardiology", "Arm pain", symptoms, anonymous, null, accept);

    [Fact]
    public async Task Create_WithoutDisclaimer_IsRejected()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _t.Consultations().CreateAsync("patient", Question(accept: false)));
    }

    [Fact]
    public async Task Create_NormalisesSpecialty_AndFlagsEmergencies()
    {
        var result = await _t.Consultations().CreateAsync("patient", Question("ألم في الصدر وضيق تنفس"));

        Assert.True(result.IsEmergency);
        Assert.NotEmpty(result.WarningSigns);
        Assert.Equal("Cardiology", result.Consultation.Specialty);
        Assert.Equal(ConsultationStatus.Open, result.Consultation.Status);
    }

    [Fact]
    public async Task Queue_ShowsSpecialtyOnly_EmergenciesFirst_AnonymousHidden()
    {
        var normal = await _t.Consultations().CreateAsync("patient", Question(anonymous: true));
        _t.Clock.Advance(TimeSpan.FromMinutes(5));
        var urgent = await _t.Consultations().CreateAsync("patient", Question("chest pain"));
        await _t.Consultations().CreateAsync("patient", new CreateConsultationRequest("Dermatology", "Rash", "Itchy rash", false, null, true));

        var queue = await _t.Doctors().GetQueueAsync("doc", 1, 20);

        Assert.Equal([urgent.Consultation.Id, normal.Consultation.Id], queue.Select(q => q.Id));
        Assert.Equal("Anonymous", queue.Single(q => q.Id == normal.Consultation.Id).PatientName);
    }

    [Fact]
    public async Task Queue_UnverifiedDoctor_IsForbidden()
    {
        await _t.AddDoctorAsync("newdoc", verified: false);

        await Assert.ThrowsAsync<ForbiddenException>(() => _t.Doctors().GetQueueAsync("newdoc", 1, 20));
    }

    [Fact]
    public async Task Answer_TakesQuestion_NotifiesPatient_AndLocksOutOtherDoctors()
    {
        var created = await _t.Consultations().CreateAsync("patient", Question());
        var id = created.Consultation.Id;

        await _t.Doctors().AnswerAsync("doc", id, "Please rest and measure your blood pressure.");
        _t.Fresh();

        var mine = await _t.Consultations().GetMineAsync("patient", id);
        Assert.Equal(ConsultationStatus.Answered, mine.Status);
        Assert.Equal("doc", mine.DoctorId);
        Assert.Single(mine.Answers);
        Assert.Contains(_t.Sent, m => m.UserId == "patient" && m.Type == NotificationType.ConsultationAnswered);

        Assert.Empty(await _t.Doctors().GetQueueAsync("doc2", 1, 20));
        await Assert.ThrowsAsync<NotFoundException>(() => _t.Doctors().AnswerAsync("doc2", id, "Second opinion"));
    }

    [Fact]
    public async Task Rating_AfterAnswer_OncePerConsultation_UpdatesProfile()
    {
        var created = await _t.Consultations().CreateAsync("patient", Question());
        var id = created.Consultation.Id;
        await Assert.ThrowsAsync<BusinessRuleException>(() => _t.Consultations().RateDoctorAsync("patient", id, 5));

        await _t.Doctors().AnswerAsync("doc", id, "Answer");
        await _t.Consultations().RateDoctorAsync("patient", id, 4);
        await Assert.ThrowsAsync<ConflictException>(() => _t.Consultations().RateDoctorAsync("patient", id, 5));

        var profile = await _t.Doctors().GetProfileAsync("doc");
        Assert.Equal(4, profile.AverageRating);
        Assert.Equal(1, profile.AnsweredCount);
    }

    [Fact]
    public async Task OtherPatients_GetNotFound()
    {
        await _t.AddUserAsync("stranger", "Stranger");
        var created = await _t.Consultations().CreateAsync("patient", Question());

        await Assert.ThrowsAsync<NotFoundException>(() => _t.Consultations().GetMineAsync("stranger", created.Consultation.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => _t.Consultations().CloseAsync("stranger", created.Consultation.Id));
    }

    [Fact]
    public async Task HealthProfile_OnlyWhenShared()
    {
        _t.Db.HealthProfiles.Add(new Shefaa.Core.Entities.HealthProfile { UserId = "patient", BloodType = "A+" });
        await _t.Db.SaveChangesAsync();
        var id = (await _t.Consultations().CreateAsync("patient", Question())).Consultation.Id;
        await _t.Doctors().AnswerAsync("doc", id, "Answer");

        await Assert.ThrowsAsync<NotFoundException>(() => _t.Doctors().GetSharedHealthProfileAsync("doc", id));

        await _t.Consultations().SetHealthProfileSharingAsync("patient", id, true);
        var shared = await _t.Doctors().GetSharedHealthProfileAsync("doc", id);
        Assert.Equal("A+", shared.BloodType);
    }

    public void Dispose() => _t.Dispose();
}
