using Afterform.Web.Data;

namespace Afterform.UnitTests;

public sealed class PortalTextTests
{
    [Theory]
    [InlineData("\uFEFFİSTANBUL@EXAMPLE.TEST\uFEFF", "i\u0307stanbul@example.test")]
    [InlineData("\u0085İ", "\u0085i\u0307")]
    [InlineData("Iİıi", "ii\u0307ıi")]
    [InlineData("ΟΣ@EXAMPLE.TEST", "ος@example.test")]
    [InlineData("\U00010400", "\U00010428")]
    public void NormalizationMatchesDefaultUnicodeLowercasing(string value, string expected) =>
        Assert.Equal(expected, new PortalText().NormalizeEmail(value));

    [Fact]
    public void MaxInputExpansionFitsTheIdentityMapping()
    {
        var input = new string('İ', 246) + "@test.xx";
        Assert.Equal(254, input.Length);
        var normalized = Assert.IsType<string>(new PortalText().NormalizeEmail(input));
        Assert.Equal(500, normalized.Length);
        Assert.InRange(normalized.Length, 1, PortalText.IdentityAddressLimit);
    }

    [Fact]
    public void TurkishSearchAndNumericTitleKeysImplementSeparateRules()
    {
        Assert.Equal("igdir _100% izmir", PortalText.FoldSearch("IĞDIR _100% İzmir"));
        var accented = PortalText.TitleKey("Tráck 2");
        var ordinary = PortalText.TitleKey("Track 2");
        Assert.Equal(accented, ordinary);
        Assert.True(ordinary.AsSpan().SequenceCompareTo(PortalText.TitleKey("Track 10")) < 0);
    }
}
