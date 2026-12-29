namespace Foundry.Domain.ContractScores.Contract;

/// <summary>A contract to score: what it declares, and whether one of its references leads to nothing.</summary>
public sealed record ContractToScore(IDeclaredContract Declared, bool HasBrokenReference)
{
    /// <summary>The same contract, beside the card of the agent that serves its API; an API of events is not judged on it.</summary>
    internal ContractToScore Beside(AgentCardStanding card) => Declared is DeclaredContract calls ? this with { Declared = calls.Beside(card) } : this;
}

/// <summary>What a contract declares that the criteria of its grid judge: <see cref="DeclaredContract"/> for calls (OpenAPI), <see cref="EventContract"/> for events (AsyncAPI).</summary>
public interface IDeclaredContract;

/// <summary>What an OpenAPI contract declares that the criteria judge: its words, and how it is used.</summary>
public sealed record DeclaredContract(ContractWording Wording, ContractUse Use) : IDeclaredContract
{
    internal DeclaredContract Beside(AgentCardStanding card) => this with { Wording = Wording with { Presentation = Wording.Presentation.Beside(card) } };
}

/// <summary>The words of a contract: the presentation of the API, and those of its operations.</summary>
public sealed record ContractWording(ContractPresentation Presentation, OperationWordings Operations);

/// <summary>What a contract says of its API as a whole: what the API is for, none when it does not tell, and what else it gives.</summary>
public sealed record ContractPresentation(string? Purpose, IReadOnlySet<ContractExtra> Extras)
{
    /// <summary>Whether the contract presents its API.</summary>
    internal Judgement Told() => Judgement.Once(!string.IsNullOrWhiteSpace(Purpose));

    /// <summary>Whether it gives this too.</summary>
    internal Judgement Gives(ContractExtra extra) => Judgement.Once(Extras.Contains(extra));

    /// <summary>Whether the agent that serves the API presents itself to the others: judged when a card is there.</summary>
    internal Judgement PresentsItsAgent() => Extras.Contains(ContractExtra.RefusedAgentCard) || Extras.Contains(ContractExtra.AgentCard) ? Gives(ContractExtra.AgentCard) : Judgement.Nothing;

    /// <summary>The same presentation, with what the team wrote beside the contract.</summary>
    internal ContractPresentation Beside(AgentCardStanding card) => card switch
    {
        AgentCardStanding.Valid => With(ContractExtra.AgentCard),
        AgentCardStanding.Invalid => With(ContractExtra.RefusedAgentCard),
        _ => this,
    };

    private ContractPresentation With(ContractExtra extra) => this with { Extras = Extras.Append(extra).ToHashSet() };

    /// <summary>Whether the API tells what happens by itself: judged when a work goes on after the answer, or when it does.</summary>
    internal Judgement SendsEvents(bool worksOn) => worksOn || Extras.Contains(ContractExtra.Events) ? Gives(ContractExtra.Events) : Judgement.Nothing;
}

/// <summary>
/// What a contract may give beside its operations: someone to ask, a guide, the terms of use, the events the API sends by
/// itself, a version of OpenAPI whose schemas are those of JSON Schema (3.1 and later), and, in a file beside it, the card of the agent
/// that serves the API, valid or not.
/// </summary>
public enum ContractExtra
{
    Contact,
    Guide,
    Terms,
    Events,
    StandardSchemas,
    AgentCard,
    RefusedAgentCard,
}

/// <summary>The card of the agent that serves an API, as the last pass of the catalogue found it beside the contract: none, valid, or with something to correct.</summary>
public enum AgentCardStanding
{
    None,
    Valid,
    Invalid,
}

/// <summary>How a contract is used: what its calls exchange, and how they are made and answered.</summary>
public sealed record ContractUse(ContractExchanges Exchanges, ContractCalls Calls);

/// <summary>What the calls of a contract exchange: the fields and parameters it declares, and the contents of its requests and responses.</summary>
public sealed record ContractExchanges(ContractFields Fields, ContractContents Contents);

/// <summary>The calls of a contract: what they go through, and its operations.</summary>
public sealed record ContractCalls(ContractEntry Entry, CallableOperations Operations);

/// <summary>What every call goes through: the addresses of the servers, and the ways to authenticate the contract declares.</summary>
public sealed record ContractEntry(ServerAddresses Servers, AccessSchemes Schemes);
