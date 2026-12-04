using Xunit;
using Shefaa.Core.Constants;
using Shefaa.Services.Consultations;

namespace Shefaa.Tests.Unit;

/// <summary>BE3-01, BE3-06: emergency detection, specialties and blood compatibility.</summary>
public class CareRulesTests
{
    [Theory]
    [InlineData("I have chest pain since morning")]
    [InlineData("عندي ألمٌ في الصدر")]          // diacritics and hamza
    [InlineData("ابني مش قادر اتنفس")]
    [InlineData("SHORTNESS   OF  BREATH")]       // case and spacing
    public void EmergencyDetector_FindsWarningSigns(string text) => Assert.True(EmergencyDetector.IsEmergency(text));

    [Theory]
    [InlineData("I have a mild headache")]
    [InlineData("عندي حكة في ايدي")]
    [InlineData(null)]
    public void EmergencyDetector_IgnoresOrdinaryText(string? text) => Assert.False(EmergencyDetector.IsEmergency(text));

    [Fact]
    public void Specialties_NormalizeIsCaseInsensitive() =>
        Assert.Equal((Specialties.Ent, (string?)null), (Specialties.Normalize(" ent "), Specialties.Normalize("Astrology")));

    [Theory]
    [InlineData("O-", "AB+", true)]
    [InlineData("O-", "O-", true)]
    [InlineData("AB+", "O+", false)]
    [InlineData("A+", "A-", false)]
    [InlineData("B-", "AB-", true)]
    public void BloodGroups_Compatibility(string donor, string recipient, bool expected) =>
        Assert.Equal(expected, BloodGroups.CanDonate(donor, recipient));

    [Fact]
    public void BloodGroups_DonorsForOMinus_IsOnlyOMinus() => Assert.Equal(["O-"], BloodGroups.DonorsFor("O-"));

    [Fact]
    public void BloodGroups_AbPlusReceivesFromAll() => Assert.Equal(8, BloodGroups.DonorsFor("AB+").Count);
}
