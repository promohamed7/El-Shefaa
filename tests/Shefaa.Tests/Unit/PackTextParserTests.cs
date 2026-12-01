using Shefaa.Services.Ocr;
using Xunit;

namespace Shefaa.Tests.Unit;

public class PackTextParserTests
{
    private static readonly IReadOnlyList<CatalogEntry> Catalog =
    [
        new(1, "Panadol", [("Paracetamol", "500 mg")]),
        new(2, "Adol", [("Paracetamol", "500 mg")]),
        new(3, "Paramol 1000", [("Paracetamol", "1000 mg")]),
        new(4, "Brufen", [("Ibuprofen", "400 mg")]),
        new(5, "Augmentin", [("Amoxicillin", "875 mg"), ("Clavulanic acid", "125 mg")]),
        new(6, "Lantus", [("Insulin glargine", "100 IU/ml")]),
    ];

    [Fact]
    public void BrandNameOnPack_PicksThatMedicine()
    {
        var result = PackTextParser.Parse("PANADOL 500 mg\nEXP 12/2027", Catalog);

        Assert.Equal(1, result.MedicineId);
        Assert.Equal("Panadol", result.MedicineName);
        Assert.Equal("BrandName", result.MatchedBy);
    }

    [Fact]
    public void BrandName_IsMatchedAsAWholeWord()
    {
        // "Adol" is inside "Panadol" but must not match there.
        var result = PackTextParser.Parse("PANADOL", Catalog);

        Assert.Equal(1, result.MedicineId);
        Assert.DoesNotContain(result.Candidates, c => c.Id == 2);
    }

    [Fact]
    public void IngredientOnly_GivesCandidatesAndNoPickWhenSeveralFit()
    {
        var result = PackTextParser.Parse("Paracetamol 500 mg", Catalog);

        Assert.Null(result.MedicineId);
        Assert.Equal([1, 2], result.Candidates.Select(c => c.Id).Order().ToArray());
    }

    [Fact]
    public void Candidates_WithAnotherStrength_AreLeftOut()
    {
        var result = PackTextParser.Parse("Paracetamol 500 mg", Catalog);

        Assert.DoesNotContain(result.Candidates, c => c.Id == 3);
    }

    [Fact]
    public void IngredientAndStrength_PickTheOnlyMatchingMedicine()
    {
        var result = PackTextParser.Parse("Paracetamol 1000 mg", Catalog);

        Assert.Equal(3, result.MedicineId);
        Assert.Equal("Ingredient", result.MatchedBy);
    }

    [Fact]
    public void MedicineWithTwoIngredients_NeedsBothOnThePack()
    {
        var both = PackTextParser.Parse("Amoxicillin 875 mg + Clavulanic acid 125 mg", Catalog);
        var onlyOne = PackTextParser.Parse("Amoxicillin 875 mg", Catalog);

        Assert.Equal(5, both.MedicineId);
        Assert.Null(onlyOne.MedicineId);
        Assert.Empty(onlyOne.Candidates);
    }

    [Fact]
    public void StrengthOnPackWithoutPerMl_StillMatchesTheCatalogStrength()
    {
        var result = PackTextParser.Parse("Insulin glargine 100 IU", Catalog);

        Assert.Equal(6, result.MedicineId);
    }

    [Fact]
    public void UnrelatedText_FindsNothing()
    {
        var result = PackTextParser.Parse("Hello world, nothing here", Catalog);

        Assert.Null(result.MedicineId);
        Assert.Empty(result.Candidates);
        Assert.Empty(result.Strengths);
        Assert.Null(result.ExpiryDate);
    }

    [Theory]
    [InlineData("Take 500mg daily", "500 mg")]
    [InlineData("0,5 mg", "0.5 mg")]
    [InlineData("250 MG", "250 mg")]
    [InlineData("50 mcg", "50 mcg")]
    public void Strength_IsReadInOneFormat(string text, string expected)
    {
        Assert.Equal(expected, Assert.Single(PackTextParser.ExtractStrengths(text)));
    }

    [Fact]
    public void SameStrengthTwice_IsReturnedOnce()
    {
        Assert.Single(PackTextParser.ExtractStrengths("Contains 500 mg per tablet, 500 mg in total"));
    }

    [Theory]
    [InlineData("EXP 12/2027", "2027-12-31")]
    [InlineData("Exp. date: 03-2028", "2028-03-31")]
    [InlineData("EXP 2027-12-15", "2027-12-15")]
    [InlineData("Use before DEC 2027", "2027-12-31")]
    [InlineData("EXP 31/12/2027", "2027-12-31")]
    [InlineData("EXP 12/27", "2027-12-31")]
    public void ExpiryDate_IsReadInCommonFormats(string text, string expected)
    {
        Assert.Equal(DateOnly.ParseExact(expected, "yyyy-MM-dd"), PackTextParser.ExtractExpiry(text));
    }

    [Fact]
    public void LabelledExpiry_WinsOverALaterDate()
    {
        var expiry = PackTextParser.ExtractExpiry("MFG 12/2028\nEXP 06/2027");

        Assert.Equal(new DateOnly(2027, 6, 30), expiry);
    }

    [Fact]
    public void WithoutALabel_TheLatestDateIsTheExpiry()
    {
        var expiry = PackTextParser.ExtractExpiry("01/2025 12/2027");

        Assert.Equal(new DateOnly(2027, 12, 31), expiry);
    }

    [Theory]
    [InlineData("EXP 13/2027")]
    [InlineData("Panadol 500 mg")]
    [InlineData("")]
    public void NoReadableDate_GivesNull(string text)
    {
        Assert.Null(PackTextParser.ExtractExpiry(text));
    }
}