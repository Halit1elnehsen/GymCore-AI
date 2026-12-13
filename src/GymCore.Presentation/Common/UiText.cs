using System.Globalization;
using System.Resources;

namespace GymCore.Presentation.Common;

internal static class UiText
{
    private static readonly TimeZoneInfo SalonZone = TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");

    public static DateTimeOffset SalonTime(DateTimeOffset timestamp) =>
        TimeZoneInfo.ConvertTime(timestamp, SalonZone);

    private static readonly ResourceManager Resources = new(
        "GymCore.Presentation.Resources.Strings",
        typeof(UiText).Assembly);

    public static string Get(string key) => Resources.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"UI resource '{key}' is missing.");

    public static string GetOrDefault(string key, string fallback) =>
        Resources.GetString(key, CultureInfo.CurrentUICulture) ?? fallback;

    public static string Format(string key, params object?[] values) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), values);
}
