using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The agent of an API as JSON: <c>owner</c>, the team that declared it; <c>card</c>, the card published (<c>null</c> when there is none), whose
/// texts whoever shows them must not trust; <c>refused</c>, for that team alone, the file not published and what to correct in it (<c>null</c> otherwise).
/// </summary>
internal sealed record ApiAgentCardView(CatalogueOwnerView Owner, AgentCardView? Card, RefusedAgentCardView? Refused)
{
    public static ApiAgentCardView Of(ApiAgentCardViewModel agent) => new(
        CatalogueOwnerView.Of(agent.Owner),
        agent.Card is { } card ? AgentCardView.Of(card) : null,
        agent.Refused is { } refused ? RefusedAgentCardView.Of(refused) : null);
}

/// <summary>The card: who the agent is, its <c>skills</c>, its <c>addresses</c>, the preferred one first, its <c>authentication</c> (empty when it asks for none), and <c>changedAt</c>, its last change.</summary>
internal sealed record AgentCardView(
    string Name,
    string Description,
    string Version,
    IReadOnlyList<AgentSkillView> Skills,
    IReadOnlyList<AgentAddressView> Addresses,
    IReadOnlyList<AgentSchemeView> Authentication,
    DateTimeOffset? ChangedAt)
{
    public static AgentCardView Of(AgentCardViewModel card) => new(
        card.Name,
        card.Description,
        card.Version,
        [.. card.Skills.Select(skill => new AgentSkillView(skill.Id, skill.Name, skill.Description, skill.Tags))],
        [.. card.Addresses.Select(address => new AgentAddressView(address.Url, address.Protocol, address.ProtocolVersion))],
        [.. card.Schemes.Select(scheme => new AgentSchemeView(scheme.Name, CodeOf(scheme.Kind), scheme.Detail.Length == 0 ? null : scheme.Detail))],
        card.ChangedAt);

    private static string CodeOf(AgentSchemeKind kind) => kind switch
    {
        AgentSchemeKind.ApiKey => "apiKey",
        AgentSchemeKind.Http => "http",
        AgentSchemeKind.OAuth2 => "oauth2",
        AgentSchemeKind.OpenIdConnect => "openIdConnect",
        AgentSchemeKind.MutualTls => "mutualTls",
        _ => "other",
    };
}

internal sealed record AgentSkillView(string Id, string Name, string Description, IReadOnlyList<string> Tags);

internal sealed record AgentAddressView(string Url, string Protocol, string ProtocolVersion);

/// <summary>A means of authentication: the name the card gives it, its <c>kind</c>, and what a caller needs to use it (<c>null</c> when the card does not say).</summary>
internal sealed record AgentSchemeView(string Name, string Kind, string? Detail);

/// <summary>The file not published, and each place to correct: the path of the field, or the number of the line of a file that is not JSON (<c>expected</c> <c>json</c>), or empty for the whole file.</summary>
internal sealed record RefusedAgentCardView(string File, IReadOnlyList<AgentCardFaultView> Faults)
{
    public static RefusedAgentCardView Of(RefusedAgentCard refused) => new(refused.File.Name, [.. refused.Faults.Select(fault => new AgentCardFaultView(fault.Place, CodeOf(fault.Expected)))]);

    private static string CodeOf(CardExpectation expected) => expected switch
    {
        CardExpectation.Json => "json",
        CardExpectation.ShorterFile => "shorterFile",
        CardExpectation.Text => "text",
        CardExpectation.Structure => "object",
        CardExpectation.List => "list",
        CardExpectation.FilledList => "filledList",
        CardExpectation.UniqueIdentifier => "uniqueIdentifier",
        _ => "definedScheme",
    };
}

internal sealed record AgentCardFaultView(string Place, string Expected);
