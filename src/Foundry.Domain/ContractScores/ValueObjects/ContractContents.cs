namespace Foundry.Domain.ContractScores;

/// <summary>A content of a request or of a response of an operation: whether it declares a schema, and an example the schema accepts.</summary>
public sealed record ContractContent(bool HasSchema, bool HasConformingExample);

/// <summary>The contents of the requests and of the responses of every operation of a contract.</summary>
public sealed record ContractContents(IReadOnlyList<ContractContent> All)
{
    /// <summary>Those with an example their schema accepts.</summary>
    internal Share Exemplified() => Share.Of(All, content => content.HasConformingExample);

    /// <summary>How many declare no schema.</summary>
    internal int WithoutSchema() => All.Count(content => !content.HasSchema);
}
