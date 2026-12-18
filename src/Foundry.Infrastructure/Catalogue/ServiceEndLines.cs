using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// An announcement of the date until which a version of an API stays served as one JSON line (FR-305, Q4), the same in the
/// file and in the database of the state: its identifier, the API, the version, the date and the one it replaces (days,
/// <c>yyyy-MM-dd</c>), the owner team and the instant. A line that cannot be read is skipped and reported.
/// </summary>
internal static class ServiceEndLines
{
    private const string Day = "yyyy-MM-dd";

    /// <summary>The line of this announcement of a date of this API.</summary>
    internal static string LineOf(ApiName api, AnnouncementId id, ServiceEndAnnouncement announcement)
    {
        var ((end, previous), trace) = (announcement.Change, announcement.Trace);
        return JsonSerializer.Serialize(new ServiceEndLine(
            id.Text, api.Value, end.Version.Value, DayText(end.Until), previous is { } replaced ? DayText(replaced) : null,
            trace.Team.Value, StoreFiles.InstantText(trace.At)), ServiceEndLineJson.Default.ServiceEndLine);
    }

    /// <summary>The identifier of the announcement of a line; none when the line cannot be read.</summary>
    internal static string? IdOf(string line, Action<string> skipped) => Read(line, skipped)?.Id;

    /// <summary>The announcements of these lines that are of this API, in their order, a line that cannot be read skipped and reported to <paramref name="skipped"/>.</summary>
    internal static ServiceEndAnnouncements AnnouncementsOf(IEnumerable<string> lines, ApiName api, Action<string> skipped) =>
        ServiceEndAnnouncements.Of(lines.Select(line => Read(line, skipped)).OfType<ServiceEndLine>().Where(line => line.Api == api.Value).Select(AnnouncementOf));

    private static ServiceEndLine? Read(string line, Action<string> skipped)
    {
        try
        {
            return JsonSerializer.Deserialize(line, ServiceEndLineJson.Default.ServiceEndLine) is { Id: not null, Api: not null, Version: not null, Until: not null, Team: not null, At: not null } read
                && TeamSpaceId.IsTeamSpace(read.Team) && IsDay(read.Until) && (read.Previous is null || IsDay(read.Previous))
                ? read
                : Skipped(skipped);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            return Skipped(skipped);
        }
    }

    private static ServiceEndLine? Skipped(Action<string> skipped)
    {
        skipped("an announcement of the calendar that cannot be read");
        return null;
    }

    private static ServiceEndAnnouncement AnnouncementOf(ServiceEndLine line) => new(
        new ServiceEndChange(new ServiceEnd(new ApiVersion(line.Version), DayOf(line.Until)), line.Previous is { } previous ? DayOf(previous) : null),
        new AnnouncementTrace(new TeamSpaceId(line.Team), StoreFiles.Instant(line.At)));

    private static bool IsDay(string text) => DateOnly.TryParseExact(text, Day, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    private static DateOnly DayOf(string text) => DateOnly.ParseExact(text, Day, CultureInfo.InvariantCulture);

    private static string DayText(DateOnly day) => day.ToString(Day, CultureInfo.InvariantCulture);
}

/// <summary>One announcement as a line. Additions only.</summary>
internal sealed record ServiceEndLine(string Id, string Api, string Version, string Until, string? Previous, string Team, string At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ServiceEndLine))]
internal sealed partial class ServiceEndLineJson : JsonSerializerContext;
