using NSubstitute;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Listings.Safety;
using Xunit;

namespace Shefaa.Tests.Unit;

public class SafetyRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 2);

    private static ExpiryRule ExpiryRule() => new(
        new SafetyOptions { MinExpiryDays = 60 },
        new FixedTimeProvider(new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero)));

    private static ListingSafetyContext Medicine(DateOnly? expiry) =>
        new(ListingType.Medicine, 1, expiry, HandoverMethod.InPerson, null);

    [Fact]
    public async Task Expiry_ExactlySixtyDaysAway_IsRejected()
    {
        var message = await ExpiryRule().CheckAsync(Medicine(Today.AddDays(60)));

        Assert.NotNull(message);
    }

    [Fact]
    public async Task Expiry_SixtyOneDaysAway_IsAccepted()
    {
        Assert.Null(await ExpiryRule().CheckAsync(Medicine(Today.AddDays(61))));
    }

    [Fact]
    public async Task Expiry_AlreadyPassed_IsRejected()
    {
        Assert.NotNull(await ExpiryRule().CheckAsync(Medicine(Today.AddDays(-1))));
    }

    [Fact]
    public async Task MedicineWithoutExpiry_IsRejected()
    {
        Assert.NotNull(await ExpiryRule().CheckAsync(Medicine(null)));
    }

    [Fact]
    public async Task EquipmentNeedsNoExpiry()
    {
        var equipment = new ListingSafetyContext(ListingType.Equipment, null, null, HandoverMethod.Pickup, null);

        Assert.Null(await ExpiryRule().CheckAsync(equipment));
    }

    private static IListingSafetyRule RuleReturning(string? message)
    {
        var rule = Substitute.For<IListingSafetyRule>();
        rule.CheckAsync(Arg.Any<ListingSafetyContext>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(message));
        return rule;
    }

    [Fact]
    public async Task Service_WhenEveryRulePasses_DoesNotThrow()
    {
        var sut = new ListingSafetyService([RuleReturning(null), RuleReturning(null)]);

        await sut.EnsureSafeAsync(Medicine(Today.AddDays(200)));
    }

    [Fact]
    public async Task Service_WhenSeveralRulesFail_RejectsOnceWithAllTheProblems()
    {
        var sut = new ListingSafetyService([RuleReturning("Problem one."), RuleReturning(null), RuleReturning("Problem two.")]);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => sut.EnsureSafeAsync(Medicine(Today.AddDays(200))));

        Assert.Contains("Problem one.", error.Message);
        Assert.Contains("Problem two.", error.Message);
    }
}