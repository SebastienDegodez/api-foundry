using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The card of the agent that serves an API, as its team declared it in the A2A format: who the agent is, what it can do, where to reach
/// it and how to prove who one is. A card is published only without fault (<see cref="Faults"/>); a field Foundry does not know is accepted.
/// </summary>
public sealed record AgentCard(CardValue Declared)
{
    public string Name => Card.Field("name").Text();

    public string Description => Card.Field("description").Text();

    public string Version => Card.Field("version").Text();

    /// <summary>What the agent can do, in the order of the card.</summary>
    public IReadOnlyList<AgentSkill> Skills => [.. Card.Field("skills").Elements().Select(skill => new AgentSkill(skill))];

    /// <summary>Where the agent answers, the first address being the preferred one.</summary>
    public IReadOnlyList<AgentAddress> Addresses => [.. Card.Field("supportedInterfaces").Elements().Select(address => new AgentAddress(address))];

    /// <summary>The means to prove who one is; none when the card asks for none.</summary>
    public IReadOnlyList<AgentScheme> Schemes => [.. Card.Field("securitySchemes").Fields().Select(scheme => new AgentScheme(scheme.Name, scheme.Field))];

    private CardField Card => new(CardPlace.Whole, Declared);

    /// <summary>The first places to correct, in the order of the rules; none when the card may be published.</summary>
    public ValueList<CardFault> Faults() => [.. AgentCardForm.FaultsOf(Card)];
}

/// <summary>Something the agent can do.</summary>
public sealed record AgentSkill
{
    private readonly CardField skill;

    internal AgentSkill(CardField skill)
    {
        this.skill = skill;
    }

    public string Id => skill.Field("id").Text();

    public string Name => skill.Field("name").Text();

    public string Description => skill.Field("description").Text();

    public ValueList<string> Tags => [.. skill.Field("tags").Elements().Select(tag => tag.Text())];
}

/// <summary>An address where the agent answers, with the protocol spoken there and its version.</summary>
public sealed record AgentAddress
{
    private readonly CardField address;

    internal AgentAddress(CardField address)
    {
        this.address = address;
    }

    public string Url => address.Field("url").Text();

    public string Protocol => address.Field("protocolBinding").Text();

    public string ProtocolVersion => address.Field("protocolVersion").Text();
}
