using Afterform.Web.Demos;

namespace Afterform.UnitTests;

public sealed class MediaRulesTests
{
    [Theory]
    [InlineData("ID3", true)]
    [InlineData("ID", false)]
    [InlineData("HTML", false)]
    public void SignatureIsBasedOnFileBytes(string header, bool expected) =>
        Assert.Equal(expected, MediaUpload.IsMp3(System.Text.Encoding.ASCII.GetBytes(header)));

    [Fact]
    public void MpegHeaderMustIdentifyLayerThreeAndUsableParameters()
    {
        Assert.True(MediaUpload.IsMp3([0xff, 0xfb, 0x90]));
        Assert.False(MediaUpload.IsMp3([0xff, 0xfd, 0x90]));
        Assert.False(MediaUpload.IsMp3([0xff, 0xfb, 0xfc]));
    }

    [Fact]
    public void DisplayNameUsesOnlyTheFinalSegmentAndKeepsUtf16WellFormed()
    {
        Assert.Equal("Ses.mp3", MediaUpload.Basename("C:\\music/  Se\u0001s.mp3 "));
        Assert.Equal(254, MediaUpload.LimitBasename(new string('a', 254) + "🎵.mp3").Length);
        Assert.Equal(255, MediaUpload.LimitBasename(new string('a', 255) + ".mp3").Length);
    }

    [Theory]
    [InlineData("bytes=2-4", 2L, 4L)]
    [InlineData("BYTES=2-", 2L, 9L)]
    [InlineData("bytes=-3", 7L, 9L)]
    [InlineData("bytes=-99", 0L, 9L)]
    [InlineData("bytes=99-", 99L, 9L)]
    [InlineData("bytes=-0", 10L, 9L)]
    [InlineData("bytes=1-999999999999999999999999", 1L, 9L)]
    public void ResolvesSupportedRanges(string header, long start, long end) =>
        Assert.Equal((start, end), MediaAudio.Range(header, 10));

    [Theory]
    [InlineData("bits=0-3")]
    [InlineData("bytes=-")]
    [InlineData("bytes=0-2,4-5")]
    [InlineData("bytes=0 - 2")]
    public void IgnoresUnsupportedRangeSyntax(string header) => Assert.Null(MediaAudio.Range(header, 10));
}
