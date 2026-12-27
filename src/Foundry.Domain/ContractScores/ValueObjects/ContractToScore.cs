namespace Foundry.Domain.ContractScores;

/// <summary>A contract to score: what it declares, and whether one of its references leads to nothing.</summary>
public sealed record ContractToScore(DeclaredContract Declared, bool HasBrokenReference);

/// <summary>What a contract declares that the criteria judge: its words, and how it is used.</summary>
public sealed record DeclaredContract(ContractWording Wording, ContractUse Use);

/// <summary>The words of a contract: the presentation of the API, none when it gives none, and those of its operations.</summary>
public sealed record ContractWording(string? Presentation, OperationWordings Operations)
{
    /// <summary>Whether the contract presents its API: one subject, met or not.</summary>
    internal Share Presented() => new(string.IsNullOrWhiteSpace(Presentation) ? 0 : 1, 1);
}

/// <summary>How a contract is used: what its calls exchange, and how they are made and answered.</summary>
public sealed record ContractUse(ContractExchanges Exchanges, ContractCalls Calls);

/// <summary>What the calls of a contract exchange: the fields and parameters it declares, and the contents of its requests and responses.</summary>
public sealed record ContractExchanges(ContractFields Fields, ContractContents Contents);

/// <summary>The calls of a contract: what they go through, and its operations.</summary>
public sealed record ContractCalls(ContractEntry Entry, CallableOperations Operations);

/// <summary>What every call goes through: the addresses of the servers, and the ways to authenticate the contract declares.</summary>
public sealed record ContractEntry(ServerAddresses Servers, AccessSchemes Schemes);
