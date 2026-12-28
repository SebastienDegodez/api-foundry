namespace Foundry.Domain.ContractScores.Contract;

/// <summary>A contract to score: what it declares, and whether one of its references leads to nothing.</summary>
public sealed record ContractToScore(IDeclaredContract Declared, bool HasBrokenReference);

/// <summary>What a contract declares that the criteria of its grid judge: <see cref="DeclaredContract"/> for calls (OpenAPI), <see cref="EventContract"/> for events (AsyncAPI).</summary>
public interface IDeclaredContract;

/// <summary>What an OpenAPI contract declares that the criteria judge: its words, and how it is used.</summary>
public sealed record DeclaredContract(ContractWording Wording, ContractUse Use) : IDeclaredContract;

/// <summary>The words of a contract: the presentation of the API, and those of its operations.</summary>
public sealed record ContractWording(ContractPresentation Presentation, OperationWordings Operations);

/// <summary>What a contract says of its API as a whole: what the API is for, none when it does not tell, and what else it gives.</summary>
public sealed record ContractPresentation(string? Purpose, IReadOnlySet<ContractExtra> Extras)
{
    /// <summary>Whether the contract presents its API.</summary>
    internal Judgement Told() => Judgement.Once(!string.IsNullOrWhiteSpace(Purpose));

    /// <summary>Whether it gives this too.</summary>
    internal Judgement Gives(ContractExtra extra) => Judgement.Once(Extras.Contains(extra));

    /// <summary>Whether the API tells what happens by itself: judged when a work goes on after the answer, or when it does.</summary>
    internal Judgement SendsEvents(bool worksOn) => worksOn || Extras.Contains(ContractExtra.Events) ? Gives(ContractExtra.Events) : Judgement.Nothing;
}

/// <summary>
/// What a contract may give beside its operations: someone to ask, a guide, the terms of use, the events the API sends by
/// itself, and a version of OpenAPI whose schemas are those of JSON Schema (3.1 and later).
/// </summary>
public enum ContractExtra
{
    Contact,
    Guide,
    Terms,
    Events,
    StandardSchemas,
}

/// <summary>How a contract is used: what its calls exchange, and how they are made and answered.</summary>
public sealed record ContractUse(ContractExchanges Exchanges, ContractCalls Calls);

/// <summary>What the calls of a contract exchange: the fields and parameters it declares, and the contents of its requests and responses.</summary>
public sealed record ContractExchanges(ContractFields Fields, ContractContents Contents);

/// <summary>The calls of a contract: what they go through, and its operations.</summary>
public sealed record ContractCalls(ContractEntry Entry, CallableOperations Operations);

/// <summary>What every call goes through: the addresses of the servers, and the ways to authenticate the contract declares.</summary>
public sealed record ContractEntry(ServerAddresses Servers, AccessSchemes Schemes);
