using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Cli;

/// <summary>
/// The list of <c>foundry call &lt;api&gt;</c> (FR-501): the one model its lines (<see cref="OperationLines"/>) and its document are
/// written from. The document is the published schema <c>schemas/operation-list.v1.json</c>: every key at each list, null when it
/// has nothing to say, and none removed nor renamed without another <see cref="SchemaVersion"/>.
/// </summary>
internal sealed record OperationListReport(string Outcome, string Api)
{
    [JsonPropertyOrder(-1)]
    public int SchemaVersion { get; } = 1;

    /// <summary>The version in force, whose contract names the operations; none without a list.</summary>
    public string? Version { get; init; }

    /// <summary>The groups, in the order of the contract; none without a list.</summary>
    public IReadOnlyList<OperationGroupReport>? Groups { get; init; }

    public CallRefusalReport? Refusal { get; init; }

    public static OperationListReport Of(string api, CallableOperationsViewModel listed) =>
        new(ApiListReport.Listed, api) { Version = listed.Version.Value, Groups = [.. listed.Groups.Select(OperationGroupReport.Of)] };

    public static OperationListReport Refused(string api, bool usage, CallRefusalReport refusal) =>
        new(usage ? CallReport.UsageError : CallReport.Unavailable, api) { Refusal = refusal };

    /// <summary>The document, on one line of ASCII, as the one of <see cref="CallReport"/>.</summary>
    public string Document() => JsonSerializer.Serialize(this, ListReportJson.Default.OperationListReport) + "\n";
}

/// <summary>A group of operations; its name is none for those the contract puts in no group.</summary>
internal sealed record OperationGroupReport(string? Group, IReadOnlyList<ListedOperationReport> Operations)
{
    public static OperationGroupReport Of(OperationGroupViewModel group) => new(group.Name, [.. group.Operations.Select(ListedOperationReport.Of)]);
}

/// <summary>
/// An operation: the name a call takes, its <c>operationId</c>, none when the contract gives none; its verb and path; whether a
/// call takes it; the option a call of it needs outside the mock, none for a reading (FR-506); its arguments.
/// </summary>
internal sealed record ListedOperationReport(string? Operation, string Key, bool Callable, string? WriteOption, IReadOnlyList<ArgumentReport> Arguments)
{
    public static ListedOperationReport Of(CallableOperationViewModel operation) =>
        new(operation.Operation?.Text, operation.Key.Value, operation.Callable, operation.Writes ? CommandModel.AllowWrite : null, [.. operation.Arguments.Select(ArgumentReport.Of)]);
}

/// <summary>An argument of a call: its name, its place in the request (<c>path</c>, typed in order, else named), and whether every call gives it.</summary>
internal sealed record ArgumentReport(string Name, string Place, bool Required)
{
    public static ArgumentReport Of(OperationArgument argument) => new(argument.Spot.Name, NameOf(argument.Spot.Place), argument.Required);

    private static string NameOf(CallPlace place) => place switch
    {
        CallPlace.Path => "path",
        CallPlace.Query => "query",
        CallPlace.Header => "header",
        _ => "body",
    };
}
