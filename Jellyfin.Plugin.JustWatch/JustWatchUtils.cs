using System;
using System.Collections.Generic;
using System.Globalization;

namespace Jellyfin.Plugin.JustWatch;

/// <summary>
/// Shared constants and helpers for JustWatch integration.
/// </summary>
public static class JustWatchUtils
{
    /// <summary>
    /// The provider/display name and the key used in <c>ProviderIds</c>.
    /// </summary>
    public const string ProviderName = "JustWatch";

    /// <summary>
    /// <c>ProviderIds</c> key holding the UTC timestamp (round-trip "O" format) of the last resolver
    /// miss. No <see cref="MediaBrowser.Controller.Providers.IExternalId"/> is registered for it, so it
    /// stays out of the metadata editor; it's just a negative cache.
    /// </summary>
    public const string CheckedProviderName = "JustWatchCheckedUtc";

    /// <summary>
    /// The public JustWatch site base URL (no trailing slash).
    /// </summary>
    public const string BaseUrl = "https://www.justwatch.com";

    /// <summary>
    /// The internal GraphQL endpoint consumed by the JustWatch web/app clients.
    /// </summary>
    public const string GraphQlEndpoint = "https://apis.justwatch.com/graphql";

    /// <summary>
    /// The season path word used by JustWatch sites not listed in <see cref="SeasonSegmentsByCountry"/>
    /// (the English-language sites: us, uk, ca, au, in, nl, dk, no, za, ...).
    /// </summary>
    public const string DefaultSeasonSegment = "season";

    /// <summary>
    /// JustWatch localizes the season path word per site, keyed by the country prefix of the fullPath
    /// (note the UK site's prefix is "uk", not "gb"). Captured live from the GraphQL API's own season
    /// <c>fullPath</c>s for every country that has a site; the casing is exactly what JustWatch serves
    /// (the German-language sites capitalize "Staffel").
    /// </summary>
    private static readonly Dictionary<string, string> SeasonSegmentsByCountry = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ar"] = "temporada",
        ["at"] = "Staffel",
        ["be"] = "saison",
        ["bg"] = "сезон",
        ["bo"] = "temporada",
        ["br"] = "temporada",
        ["ch"] = "Staffel",
        ["cl"] = "temporada",
        ["co"] = "temporada",
        ["cr"] = "temporada",
        ["cz"] = "rada",
        ["de"] = "Staffel",
        ["ec"] = "temporada",
        ["es"] = "temporada",
        ["fi"] = "kausi",
        ["fr"] = "saison",
        ["gr"] = "σεζόν",
        ["gt"] = "temporada",
        ["hr"] = "sezona",
        ["hu"] = "evad",
        ["it"] = "stagione",
        ["jp"] = "シーズン",
        ["kr"] = "시즌",
        ["mx"] = "temporada",
        ["pe"] = "temporada",
        ["pl"] = "sezon",
        ["pt"] = "temporada",
        ["ro"] = "sezon",
        ["ru"] = "сезон",
        ["se"] = "säsong",
        ["sk"] = "sezóna",
        ["tr"] = "sezon",
        ["tw"] = "季",
        ["ve"] = "temporada",
    };

    /// <summary>
    /// Builds a public JustWatch URL from a stored provider id.
    /// </summary>
    /// <remarks>
    /// The stored id is expected to be a JustWatch <c>fullPath</c> (e.g. <c>/us/movie/the-matrix</c>).
    /// Absolute URLs and bare slugs are tolerated.
    /// </remarks>
    /// <param name="id">The stored JustWatch provider id.</param>
    /// <returns>An absolute JustWatch URL, or <see langword="null"/> if the id is empty.</returns>
    public static string? BuildUrl(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        if (id.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || id.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return id;
        }

        return id[0] == '/' ? BaseUrl + id : BaseUrl + "/" + id;
    }

    /// <summary>
    /// Gets the localized season path word for the JustWatch site a fullPath belongs to, e.g.
    /// "stagione" for "/it/serie-tv/the-office". Unknown or missing countries get
    /// <see cref="DefaultSeasonSegment"/>.
    /// </summary>
    /// <param name="fullPath">A JustWatch fullPath, bare slug, or absolute justwatch.com URL.</param>
    /// <returns>The season path word for that site.</returns>
    public static string GetSeasonSegment(string? fullPath)
    {
        var country = GetCountryPrefix(fullPath);
        return country is not null && SeasonSegmentsByCountry.TryGetValue(country, out var segment)
            ? segment
            : DefaultSeasonSegment;
    }

    /// <summary>
    /// Builds a JustWatch season <c>fullPath</c> (id form) from a series id and season number, using
    /// the site's localized season word. For example, "/us/tv-show/blakes-7" with season 1 gives
    /// "/us/tv-show/blakes-7/season-1", and "/it/serie-tv/the-office" gives
    /// "/it/serie-tv/the-office/stagione-1".
    /// </summary>
    /// <param name="seriesId">The series' JustWatch id (fullPath).</param>
    /// <param name="seasonNumber">The season number.</param>
    /// <returns>The season <c>fullPath</c>, or <see langword="null"/> if the series id is empty.</returns>
    public static string? BuildSeasonId(string? seriesId, int seasonNumber)
        => string.IsNullOrWhiteSpace(seriesId)
            ? null
            : string.Create(
                CultureInfo.InvariantCulture,
                $"{seriesId.TrimEnd('/')}/{GetSeasonSegment(seriesId)}-{seasonNumber}");

    /// <summary>
    /// Rewrites an English "season-N" id on a non-English site to that site's word, e.g.
    /// "/it/serie-tv/x/season-1" becomes "/it/serie-tv/x/stagione-1". Other ids are returned unchanged.
    /// </summary>
    /// <param name="seasonId">A stored season id.</param>
    /// <returns>The corrected id, or <paramref name="seasonId"/> itself if it needs no repair.</returns>
    public static string? RepairSeasonId(string? seasonId)
    {
        if (string.IsNullOrWhiteSpace(seasonId))
        {
            return seasonId;
        }

        var slash = seasonId.LastIndexOf('/');
        if (slash < 0)
        {
            return seasonId;
        }

        var tail = seasonId.AsSpan(slash + 1);
        var prefix = DefaultSeasonSegment + "-";
        if (!tail.StartsWith(prefix, StringComparison.Ordinal)
            || tail.Length == prefix.Length
            || !IsAsciiDigits(tail[prefix.Length..]))
        {
            return seasonId;
        }

        var segment = GetSeasonSegment(seasonId);
        if (string.Equals(segment, DefaultSeasonSegment, StringComparison.Ordinal))
        {
            return seasonId;
        }

        return string.Concat(seasonId.AsSpan(0, slash + 1), segment, tail[DefaultSeasonSegment.Length..]);
    }

    /// <summary>
    /// Builds a JustWatch season URL from a series id and season number. For example,
    /// "/us/tv-show/blakes-7" with season 1 gives "/us/tv-show/blakes-7/season-1".
    /// </summary>
    /// <param name="seriesId">The series' JustWatch id (fullPath).</param>
    /// <param name="seasonNumber">The season number.</param>
    /// <returns>An absolute JustWatch season URL, or <see langword="null"/> if the series id is empty.</returns>
    public static string? BuildSeasonUrl(string? seriesId, int seasonNumber)
        => BuildUrl(BuildSeasonId(seriesId, seasonNumber));

    /// <summary>
    /// Decides whether an unmatched item is still within its negative-cache window and should be
    /// skipped this run, based on the stored <see cref="CheckedProviderName"/> marker.
    /// </summary>
    /// <param name="checkedUtcMarker">The stored marker (round-trip UTC timestamp), or null/empty.</param>
    /// <param name="recheckUnmatchedDays">Days before re-checking a miss; 0 or less means never re-check.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns><see langword="true"/> to skip the item (miss still cached); otherwise re-attempt it.</returns>
    public static bool ShouldSkipUnmatched(string? checkedUtcMarker, int recheckUnmatchedDays, DateTime utcNow)
    {
        if (string.IsNullOrEmpty(checkedUtcMarker)
            || !DateTime.TryParse(checkedUtcMarker, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var lastChecked))
        {
            return false;
        }

        return recheckUnmatchedDays <= 0
            || utcNow < lastChecked.ToUniversalTime().AddDays(recheckUnmatchedDays);
    }

    /// <summary>
    /// Extracts the country prefix (first path segment) from a fullPath, bare slug, or absolute URL.
    /// </summary>
    private static string? GetCountryPrefix(string? fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
        {
            return null;
        }

        var path = fullPath.AsSpan().Trim();
        var scheme = path.IndexOf("://", StringComparison.Ordinal);
        if (scheme >= 0)
        {
            // Absolute URL: drop "scheme://host".
            path = path[(scheme + 3)..];
            var hostEnd = path.IndexOf('/');
            path = hostEnd < 0 ? ReadOnlySpan<char>.Empty : path[hostEnd..];
        }

        path = path.TrimStart('/');
        var end = path.IndexOf('/');
        var country = end < 0 ? path : path[..end];
        return country.IsEmpty ? null : country.ToString();
    }

    private static bool IsAsciiDigits(ReadOnlySpan<char> value)
    {
        foreach (var c in value)
        {
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }
        }

        return true;
    }
}
