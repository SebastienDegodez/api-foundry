namespace Foundry.Domain.ContractScores.Contract;

/// <summary>A content of a request or of a response of an operation: where it is, and whether it gives examples, all accepted by its schema.</summary>
public sealed record ContractContent(ContractPlace Place, bool HasConformingExample) : IPlaced;

/// <summary>The contents of the requests and of the responses of every operation of a contract.</summary>
public sealed record ContractContents(IReadOnlyList<ContractContent> All)
{
    /// <summary>Those with an example their schema accepts.</summary>
    internal Judgement Exemplified() => Judgement.Of(All, content => content.HasConformingExample);
}
