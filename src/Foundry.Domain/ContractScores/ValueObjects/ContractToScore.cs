namespace Foundry.Domain.ContractScores;

/// <summary>What a contract declares that its score judges: its words, and what its calls exchange.</summary>
public sealed record ContractToScore(ContractWording Wording, ContractExchanges Exchanges);

/// <summary>The words of a contract: the presentation of the API, none when it gives none, and those of its operations.</summary>
public sealed record ContractWording(string? Presentation, OperationWordings Operations)
{
    /// <summary>Whether the contract presents its API: one subject, met or not.</summary>
    internal Share Presented() => new(string.IsNullOrWhiteSpace(Presentation) ? 0 : 1, 1);
}

/// <summary>What the calls of a contract exchange: the fields and parameters it declares, and the contents of its requests and responses.</summary>
public sealed record ContractExchanges(ContractFields Fields, ContractContents Contents)
{
    /// <summary>
    /// The fields whose schema tells the permitted values, out of the fields and of the contents that declare no schema at all:
    /// a contract that hides its fields never scores better than one that shows them.
    /// </summary>
    internal Share Precise() => Fields.Precise().WithUnmet(Contents.WithoutSchema());
}
