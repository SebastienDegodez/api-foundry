namespace Foundry.Domain.Catalogue;

/// <summary>
/// The prints of the two shapes a comparison compared (FR-301, NFR-03): the one in force and the one proposed. A pass that
/// finds the same prints computes nothing again.
/// </summary>
public sealed record ComparisonPrint(OperationsPrint Current, OperationsPrint Proposed)
{
    /// <summary>Whether the version proposed has the shape and the version of the one in force: then it proposes nothing.</summary>
    public bool ProposesNothing() => Current == Proposed;

    /// <summary>Whether the shape in force it compared has this print.</summary>
    public bool HasCurrent(OperationsPrint print) => Current == print;

    /// <summary>The digest of the shape proposed.</summary>
    internal string ProposedDigest() => Proposed.Digest;
}
