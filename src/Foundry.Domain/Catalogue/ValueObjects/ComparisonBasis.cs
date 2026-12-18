namespace Foundry.Domain.Catalogue;

/// <summary>What a comparison compared (FR-301): the two versions, and the prints of their shapes.</summary>
public sealed record ComparisonBasis(ComparedVersions Versions, ComparisonPrint Print)
{
    /// <summary>Whether the shape in force it compared has this print.</summary>
    internal bool HasCurrent(OperationsPrint print) => Print.HasCurrent(print);

    internal string ProposedDigest() => Print.ProposedDigest();
}
