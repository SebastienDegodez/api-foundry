using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Cli;

/// <summary>
/// The list of <c>foundry migrate</c> (FR-505): the one model its lines (<see cref="MigrationLines"/>) and its document are
/// written from. The document is the published schema <c>schemas/migration-calls.v1.json</c>: every key at each list, null when
/// it has nothing to say, and none removed nor renamed without another <see cref="SchemaVersion"/>.
/// </summary>
internal sealed record MigrationReport(string Outcome, string Api, string? From, string To)
{
    [JsonPropertyOrder(-1)]
    public int SchemaVersion { get; } = 1;

    /// <summary>How many calls the breaking changes touch, one per line of code; none without a list.</summary>
    public int? TouchedCalls { get; init; }

    public IReadOnlyList<TouchedCallReport>? Calls { get; init; }

    /// <summary>The breaking changes of the operations used that no line shows, which are not counted.</summary>
    public IReadOnlyList<BreakingChangeReport>? ToCheck { get; init; }

    /// <summary>The lines that no longer compile and that no breaking change explains, which are not counted.</summary>
    public IReadOnlyList<UnexplainedLineReport>? Unexplained { get; init; }

    /// <summary>How many lines did not compile before the migration, which are not counted.</summary>
    public int? AlreadyFailing { get; init; }

    /// <summary>What the compiler did not read to the end: calls may be missing from the list.</summary>
    public IReadOnlyList<UnreadPlaceReport>? Unread { get; init; }

    public CallRefusalReport? Refusal { get; init; }

    public static MigrationReport Of(TouchedCallsViewModel touched) =>
        new(ApiListReport.Listed, touched.Migration.From.Name.Value, touched.Migration.From.Version.Value, touched.Migration.To.Value)
        {
            TouchedCalls = touched.Calls.Count,
            Calls = [.. touched.Calls.Select(call => new TouchedCallReport(call.Line.File.Value, call.Line.Number, [.. call.Changes.Select(BreakingChangeReport.Of)]))],
            ToCheck = [.. touched.ToCheck.Select(BreakingChangeReport.Of)],
            Unexplained = [.. touched.Unexplained.Select(line => new UnexplainedLineReport(line.Line.File.Value, line.Line.Number, line.Message))],
            AlreadyFailing = touched.AlreadyFailing,
            Unread = [.. touched.Unread.Select(UnreadPlaceReport.Of)],
        };

    /// <summary>The document, on one line of ASCII, as the one of <see cref="CallReport"/>.</summary>
    public string Document() => JsonSerializer.Serialize(this, MigrationReportJson.Default.MigrationReport) + "\n";
}

/// <summary>A touched call: its file, from the folder the command runs in, its line, and the breaking changes that touch it.</summary>
internal sealed record TouchedCallReport(string File, int Line, IReadOnlyList<BreakingChangeReport> Changes);

/// <summary>A breaking change, as the « Changements » page of the portal gives it: its operation, its place and what changed there.</summary>
internal sealed record BreakingChangeReport(string Operation, string Key, string Part, IReadOnlyList<string> Location, string Kind, string Sign)
{
    /// <summary>What was removed or added: the value of an enumeration, a type; none for a change that has none.</summary>
    public string? Value { get; init; }

    public static BreakingChangeReport Of(ClassifiedChange change)
    {
        var (operation, part, fact) = (change.Place.Operation, change.Place.Part, change.What.Fact);
        return new BreakingChangeReport(operation.Name, (operation.Address.Method + " " + operation.Address.Path).Trim(), part.Part, [.. part.Location], fact.Kind, change.What.Ruling.Sign)
        {
            Value = fact.Value.Length > 0 ? fact.Value : null,
        };
    }
}

/// <summary>A line that no longer compiles and that no breaking change explains, with what the compiler says of it, in English.</summary>
internal sealed record UnexplainedLineReport(string File, int Line, string Message);

/// <summary>A project, a file or a folder not read to the end, from the folder the command runs in; its framework when only that one was not.</summary>
internal sealed record UnreadPlaceReport(string Path, string? Framework)
{
    public static UnreadPlaceReport Of(UnreadPlace place) => new(place.Path.Value, place.Framework.Length > 0 ? place.Framework : null);

    public override string ToString() => Path + (Framework is null ? string.Empty : " (" + Framework + ")");
}

/// <summary>The JSON of the list, generated at build time (Native AOT, no reflection): camel-case names, null written.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(MigrationReport))]
internal sealed partial class MigrationReportJson : JsonSerializerContext;
