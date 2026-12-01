using Shefaa.Services.Listings;
using Xunit;

namespace Shefaa.Tests.Unit;

public class ImageRulesTests
{
    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    [InlineData("image/webp")]
    [InlineData("IMAGE/PNG")]
    public void SupportedTypes_AreAccepted(string contentType)
    {
        Assert.Null(ImageRules.Validate(contentType, 1000));
    }

    [Theory]
    [InlineData("image/gif")]
    [InlineData("text/plain")]
    [InlineData("application/pdf")]
    public void OtherTypes_AreRejected(string contentType)
    {
        Assert.NotNull(ImageRules.Validate(contentType, 1000));
    }

    [Fact]
    public void EmptyFile_IsRejected()
    {
        Assert.NotNull(ImageRules.Validate("image/png", 0));
    }

    [Fact]
    public void FileOverFiveMegabytes_IsRejected()
    {
        Assert.Null(ImageRules.Validate("image/png", ImageRules.MaxBytes));
        Assert.NotNull(ImageRules.Validate("image/png", ImageRules.MaxBytes + 1));
    }

    [Theory]
    [InlineData("image/jpeg", ".jpg")]
    [InlineData("image/png", ".png")]
    [InlineData("image/webp", ".webp")]
    public void Extension_MatchesTheType(string contentType, string expected)
    {
        Assert.Equal(expected, ImageRules.ExtensionFor(contentType));
    }
}