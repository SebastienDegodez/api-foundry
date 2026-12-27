using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Cli;

/// <summary>
/// The list of <c>foundry apis</c> (FR-501): the one model its lines (<see cref="ApiLines"/>) and its document are written from.
/// The document is the published schema <c>schemas/api-list.v1.json</c>: every key at each list, null when it has nothing to say,
/// and none removed nor renamed without another <see cref="SchemaVersion"/>.
/// </summary>
internal sealed record ApiListReport(string Outcome, string? Scope)
{
    /// <summary>The outcome of a list, of <c>foundry apis</c> and of <c>foundry call &lt;api&gt;</c>.</summary>
    public const string Listed = "listed";

    [JsonPropertyOrder(-1)]
    public int SchemaVersion { get; } = 1;

    /// <summary>When the catalogue was last read; none before the first pass, or without a list.</summary>
    public DateTimeOffset? ReadAt { get; init; }

    /// <summary>The APIs, by name; none without a list.</summary>
    public IReadOnlyList<ListedApiReport>? Apis { get; init; }

    public CallRefusalReport? Refusal { get; init; }

    public static ApiListReport Of(CatalogueScopeChoice scope, DiscoveredApisViewModel discovered) =>
        new(Listed, NameOf(scope)) { ReadAt = discovered.ReadAt, Apis = [.. discovered.Apis.Select(ListedApiReport.Of)] };

    /// <summary>The report of a list that was not made; the scope is none when the person chose two.</summary>
    public static ApiListReport Refused(CatalogueScopeChoice? scope, bool usage, CallRefusalReport refusal) =>
        new(usage ? CallReport.UsageError : CallReport.Unavailable, scope is { } chosen ? NameOf(chosen) : null) { Refusal = refusal };

    /// <summary>The document, on one line of ASCII, as the one of <see cref="CallReport"/>.</summary>
    public string Document() => JsonSerializer.Serialize(this, ListReportJson.Default.ApiListReport) + "\n";

    /// <summary>The scope, as the option that chooses it names it.</summary>
    private static string NameOf(CatalogueScopeChoice scope) => scope switch
    {
        CatalogueScopeChoice.Mine => "mine",
        CatalogueScopeChoice.Common => "unowned",
        _ => "all",
    };
}

/// <summary>An API of the list: its import date is none when Microcks gives none, its divergences when no traffic was observed or no team owns it, the status of its contract when it has no points.</summary>
internal sealed record ListedApiReport(string Name, string Version, string Protocol, ApiOwnerReport Owner, DateTimeOffset? ImportedAt, DiscoveredDivergencesViewModel? Divergences, DiscoveredScoreViewModel? Score)
{
    public static ListedApiReport Of(DiscoveredApiViewModel api) =>
        new(api.Api.Name.Value, api.Api.Version.Value, api.Facts.Protocol.Name, ApiOwnerReport.Of(api.Facts.Owner), api.ImportedAt, api.Divergences, api.Score);
}

/// <summary>The owner of an API of the list: its teams (<c>team</c>), no team (<c>unowned</c>), or one Foundry cannot tell (<c>unknown</c>).</summary>
internal sealed record ApiOwnerReport(string Kind, IReadOnlyList<string> Teams)
{
    public const string Unowned = "unowned";
    public const string Unknown = "unknown";

    public static ApiOwnerReport Of(ApiOwner owner) => new(KindOf(owner), [.. owner.Teams.Select(team => team.Value)]);

    private static string KindOf(ApiOwner owner)
    {
        if (owner.IsUnknown())
        {
            return Unknown;
        }
        return owner.IsCommon() ? Unowned : "team";
    }
}

/// <summary>The JSON of the two lists, generated at build time (Native AOT, no reflection): camel-case names, null written.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ApiListReport))]
[JsonSerializable(typeof(OperationListReport))]
internal sealed partial class ListReportJson : JsonSerializerContext;
