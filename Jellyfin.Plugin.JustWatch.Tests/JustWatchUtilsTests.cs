using Jellyfin.Plugin.JustWatch;
using Xunit;

namespace Jellyfin.Plugin.JustWatch.Tests;

public class JustWatchUtilsTests
{
    [Fact]
    public void BuildUrl_FullPath_PrependsDomain()
    {
        Assert.Equal("https://www.justwatch.com/us/movie/the-matrix", JustWatchUtils.BuildUrl("/us/movie/the-matrix"));
    }

    [Fact]
    public void BuildUrl_SlugWithoutLeadingSlash_AddsSlash()
    {
        Assert.Equal("https://www.justwatch.com/us/movie/the-matrix", JustWatchUtils.BuildUrl("us/movie/the-matrix"));
    }

    [Fact]
    public void BuildUrl_AbsoluteHttpsUrl_PassesThrough()
    {
        Assert.Equal("https://www.justwatch.com/x", JustWatchUtils.BuildUrl("https://www.justwatch.com/x"));
    }

    [Fact]
    public void BuildUrl_AbsoluteHttpUrl_PassesThrough()
    {
        Assert.Equal("http://example.com/x", JustWatchUtils.BuildUrl("http://example.com/x"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BuildUrl_EmptyOrWhitespace_ReturnsNull(string? id)
    {
        Assert.Null(JustWatchUtils.BuildUrl(id));
    }

    [Fact]
    public void ProviderName_IsJustWatch()
    {
        Assert.Equal("JustWatch", JustWatchUtils.ProviderName);
    }

    [Fact]
    public void BuildSeasonUrl_AppendsSeasonSegment()
    {
        Assert.Equal(
            "https://www.justwatch.com/us/tv-show/blakes-7/season-1",
            JustWatchUtils.BuildSeasonUrl("/us/tv-show/blakes-7", 1));
    }

    [Fact]
    public void BuildSeasonUrl_BareSlug_IsNormalized()
    {
        Assert.Equal(
            "https://www.justwatch.com/us/tv-show/x/season-2",
            JustWatchUtils.BuildSeasonUrl("us/tv-show/x", 2));
    }

    [Fact]
    public void BuildSeasonUrl_NullSeriesId_ReturnsNull()
    {
        Assert.Null(JustWatchUtils.BuildSeasonUrl(null, 1));
    }

    [Fact]
    public void BuildSeasonId_AppendsSeasonSegment()
    {
        Assert.Equal("/us/tv-show/blakes-7/season-3", JustWatchUtils.BuildSeasonId("/us/tv-show/blakes-7", 3));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BuildSeasonId_EmptySeriesId_ReturnsNull(string? seriesId)
    {
        Assert.Null(JustWatchUtils.BuildSeasonId(seriesId, 1));
    }

    // Expected values are the season fullPaths JustWatch's own API returns for each site (issue #13).
    [Theory]
    [InlineData("/us/tv-show/the-office", "/us/tv-show/the-office/season-1")]
    [InlineData("/uk/tv-series/the-office", "/uk/tv-series/the-office/season-1")]
    [InlineData("/nl/tv-series/breaking-bad", "/nl/tv-series/breaking-bad/season-1")]
    [InlineData("/it/serie-tv/the-office", "/it/serie-tv/the-office/stagione-1")]
    [InlineData("/fr/serie/the-office", "/fr/serie/the-office/saison-1")]
    [InlineData("/be/serie/breaking-bad", "/be/serie/breaking-bad/saison-1")]
    [InlineData("/de/Serie/Breaking-Bad", "/de/Serie/Breaking-Bad/Staffel-1")]
    [InlineData("/at/Serie/Breaking-Bad", "/at/Serie/Breaking-Bad/Staffel-1")]
    [InlineData("/ch/Serie/Breaking-Bad", "/ch/Serie/Breaking-Bad/Staffel-1")]
    [InlineData("/es/serie/breaking-bad", "/es/serie/breaking-bad/temporada-1")]
    [InlineData("/ar/serie/breaking-bad", "/ar/serie/breaking-bad/temporada-1")]
    [InlineData("/br/serie/breaking-bad", "/br/serie/breaking-bad/temporada-1")]
    [InlineData("/pt/serie/ruptura-total", "/pt/serie/ruptura-total/temporada-1")]
    [InlineData("/pl/serial/breaking-bad", "/pl/serial/breaking-bad/sezon-1")]
    [InlineData("/se/tv-serie/breaking-bad", "/se/tv-serie/breaking-bad/säsong-1")]
    [InlineData("/fi/sarja/breaking-bad", "/fi/sarja/breaking-bad/kausi-1")]
    [InlineData("/cz/serial/pernikovy-tata", "/cz/serial/pernikovy-tata/rada-1")]
    [InlineData("/hu/tv-sorozat/total-szivas", "/hu/tv-sorozat/total-szivas/evad-1")]
    [InlineData("/ru/сериал/breaking-bad", "/ru/сериал/breaking-bad/сезон-1")]
    [InlineData("/gr/τηλεοπτική-σειρά/breaking-bad", "/gr/τηλεοπτική-σειρά/breaking-bad/σεζόν-1")]
    [InlineData("/jp/テレビ番組/breaking-bad", "/jp/テレビ番組/breaking-bad/シーズン-1")]
    [InlineData("/kr/TV-프로그램/beureiking-baedeu", "/kr/TV-프로그램/beureiking-baedeu/시즌-1")]
    [InlineData("/tw/節目/the-body", "/tw/節目/the-body/季-1")]
    [InlineData("it/serie-tv/x", "it/serie-tv/x/stagione-1")]
    [InlineData("/IT/serie-tv/x", "/IT/serie-tv/x/stagione-1")]
    [InlineData("/it/serie-tv/x/", "/it/serie-tv/x/stagione-1")]
    [InlineData("https://www.justwatch.com/it/serie-tv/x", "https://www.justwatch.com/it/serie-tv/x/stagione-1")]
    [InlineData("http://justwatch.com/de/Serie/X", "http://justwatch.com/de/Serie/X/Staffel-1")]
    public void BuildSeasonId_UsesLocalizedSeasonSegment(string seriesId, string expected)
    {
        Assert.Equal(expected, JustWatchUtils.BuildSeasonId(seriesId, 1));
    }

    [Fact]
    public void BuildSeasonUrl_LocalizedSite_UsesLocalizedSegment()
    {
        Assert.Equal(
            "https://www.justwatch.com/it/serie-tv/the-office/stagione-2",
            JustWatchUtils.BuildSeasonUrl("/it/serie-tv/the-office", 2));
    }

    [Theory]
    [InlineData(null, "season")]
    [InlineData("", "season")]
    [InlineData("/", "season")]
    [InlineData("/zz/tv-show/x", "season")]
    [InlineData("https://www.justwatch.com", "season")]
    [InlineData("/it/serie-tv/x", "stagione")]
    [InlineData("/de/Serie/x", "Staffel")]
    public void GetSeasonSegment_ByCountryPrefix(string? fullPath, string expected)
    {
        Assert.Equal(expected, JustWatchUtils.GetSeasonSegment(fullPath));
    }

    [Theory]
    [InlineData("/it/serie-tv/the-office/season-1", "/it/serie-tv/the-office/stagione-1")]
    [InlineData("/de/Serie/Breaking-Bad/season-12", "/de/Serie/Breaking-Bad/Staffel-12")]
    [InlineData("/se/tv-serie/breaking-bad/season-3", "/se/tv-serie/breaking-bad/säsong-3")]
    [InlineData("https://www.justwatch.com/fr/serie/x/season-2", "https://www.justwatch.com/fr/serie/x/saison-2")]
    public void RepairSeasonId_LegacyEnglishIdOnLocalizedSite_IsRewritten(string stored, string expected)
    {
        Assert.Equal(expected, JustWatchUtils.RepairSeasonId(stored));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/us/tv-show/blakes-7/season-1")] // English site: already correct
    [InlineData("/uk/tv-series/x/season-1")]
    [InlineData("/it/serie-tv/x/stagione-1")] // already localized
    [InlineData("/it/serie-tv/x")] // not a season path
    [InlineData("/it/serie-tv/x/season-")] // no number
    [InlineData("/it/serie-tv/x/season-one")] // hand-entered oddity
    [InlineData("/it/serie-tv/x/Season-1")] // not the generated (lowercase) form
    [InlineData("/it/serie-tv/season-finale")]
    public void RepairSeasonId_OtherIds_AreUnchanged(string? stored)
    {
        Assert.Equal(stored, JustWatchUtils.RepairSeasonId(stored));
    }

    private static readonly System.DateTime _now = new(2026, 6, 16, 12, 0, 0, System.DateTimeKind.Utc);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-date")]
    public void ShouldSkipUnmatched_NoOrBadMarker_DoesNotSkip(string? marker)
    {
        Assert.False(JustWatchUtils.ShouldSkipUnmatched(marker, 30, _now));
    }

    [Fact]
    public void ShouldSkipUnmatched_WithinWindow_Skips()
    {
        var tenDaysAgo = _now.AddDays(-10).ToString("O", System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(JustWatchUtils.ShouldSkipUnmatched(tenDaysAgo, 30, _now));
    }

    [Fact]
    public void ShouldSkipUnmatched_PastWindow_DoesNotSkip()
    {
        var fortyDaysAgo = _now.AddDays(-40).ToString("O", System.Globalization.CultureInfo.InvariantCulture);
        Assert.False(JustWatchUtils.ShouldSkipUnmatched(fortyDaysAgo, 30, _now));
    }

    [Fact]
    public void ShouldSkipUnmatched_ZeroDays_NeverRechecks()
    {
        var longAgo = _now.AddDays(-9999).ToString("O", System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(JustWatchUtils.ShouldSkipUnmatched(longAgo, 0, _now));
    }
}
