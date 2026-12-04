using Xunit;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shefaa.Core.Constants;
using Shefaa.Services.Contracts;
using Shefaa.Services.Triage;

namespace Shefaa.Tests.Unit;

/// <summary>BE3-09: emergency first, model suggestions checked, rules as the fallback.</summary>
public class TriageTests
{
    private static readonly TriageOptions Options = new() { MaxFollowUps = 3 };

    private static TriageService Service(ITriageModel model) => new(model, Options, NullLogger<TriageService>.Instance);

    private static ITriageModel Model(TriageSuggestion? suggestion)
    {
        var model = Substitute.For<ITriageModel>();
        model.SuggestAsync(default!, default, default).ReturnsForAnyArgs(suggestion);
        return model;
    }

    private static TriageRequest Request(string symptoms, int answers = 0) =>
        new(symptoms, 30, Enumerable.Range(0, answers).Select(i => new TriageTurn($"Q{i}", "no")).ToList());

    [Fact]
    public async Task Emergency_StopsBeforeTheModel()
    {
        var model = Model(new TriageSuggestion(null, Specialties.Dermatology, TriageUrgency.Low, "fine"));

        var result = await Service(model).AssessAsync(Request("severe bleeding from my arm"));

        Assert.True(result.IsEmergency);
        Assert.Equal(TriageUrgency.Emergency, result.Urgency);
        await model.DidNotReceiveWithAnyArgs().SuggestAsync(default!, default, default);
    }

    [Fact]
    public async Task ModelRecommendation_IsUsed()
    {
        var result = await Service(Model(new TriageSuggestion(null, "dermatology", TriageUrgency.Medium, "Book a session.")))
            .AssessAsync(Request("itchy rash"));

        Assert.Equal((Specialties.Dermatology, TriageUrgency.Medium, TriageService.SourceAi), (result.Specialty, result.Urgency, result.Source));
        Assert.False(string.IsNullOrEmpty(result.Disclaimer));
    }

    [Fact]
    public async Task ModelQuestion_IsIgnoredAfterMaxFollowUps()
    {
        var model = Model(new TriageSuggestion("Anything else?", null, null, null));

        var early = await Service(model).AssessAsync(Request("itchy rash"));
        var late = await Service(model).AssessAsync(Request("itchy rash", answers: 3));

        Assert.Equal("Anything else?", early.FollowUpQuestion);
        Assert.Null(late.FollowUpQuestion);
        Assert.Equal((Specialties.Dermatology, TriageService.SourceRules), (late.Specialty, late.Source));
    }

    [Fact]
    public async Task UnknownSpecialty_OrFailingModel_FallsBackToRules()
    {
        var invalid = await Service(Model(new TriageSuggestion(null, "Astrology", TriageUrgency.Low, null))).AssessAsync(Request("toothache"));
        var failing = Substitute.For<ITriageModel>();
        failing.SuggestAsync(default!, default, default).ReturnsForAnyArgs<TriageSuggestion?>(_ => throw new HttpRequestException("down"));
        var failed = await Service(failing).AssessAsync(Request("ألم في الضرس"));

        Assert.Equal((Specialties.Dentistry, TriageService.SourceRules), (invalid.Specialty, invalid.Source));
        Assert.Equal(Specialties.Dentistry, failed.Specialty);
    }

    [Fact]
    public async Task ModelEmergency_IsTrusted()
    {
        var result = await Service(Model(new TriageSuggestion(null, Specialties.Neurology, TriageUrgency.Emergency, null)))
            .AssessAsync(Request("sudden weakness in one side"));

        Assert.True(result.IsEmergency);
    }

    [Theory]
    [InlineData("my ear hurts", Specialties.Ent)]
    [InlineData("heart racing at night", Specialties.Cardiology)]   // "ear" must not match "heart"
    [InlineData("عندي اسهال ووجع في البطن", Specialties.Gastroenterology)]
    [InlineData("I feel anxious and can't sleep", Specialties.Psychiatry)]
    public void Rules_MatchSpecialty(string text, string expected) => Assert.Equal(expected, TriageRules.MatchSpecialty(text));

    [Fact]
    public async Task Rules_AskOnce_ThenGeneralPractice()
    {
        var service = Service(new NoTriageModel());

        var first = await service.AssessAsync(Request("I feel tired"));
        var second = await service.AssessAsync(Request("I feel tired", answers: 1));

        Assert.Equal(TriageRules.GeneralQuestion, first.FollowUpQuestion);
        Assert.Equal(Specialties.GeneralPractice, second.Specialty);
    }

    [Theory]
    [InlineData("{\"followUpQuestion\":null,\"specialty\":\"ENT\",\"urgency\":\"High\",\"advice\":\"x\"}", "ENT")]
    [InlineData("Sure! {\"specialty\":\"Cardiology\",\"urgency\":\"medium\"} done", "Cardiology")]
    public void ClaudeReply_IsParsed(string text, string specialty) => Assert.Equal(specialty, ClaudeTriageModel.Parse(text)!.Specialty);

    [Theory]
    [InlineData("no json here")]
    [InlineData("{\"urgency\": \"Soon\"}")]
    public void ClaudeReply_Unreadable_IsNull(string text) => Assert.Null(ClaudeTriageModel.Parse(text));
}
