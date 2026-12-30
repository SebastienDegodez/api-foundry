using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The fields of a message, in the order of the file, and the numbers and the names it keeps for no field (<c>reserved</c>), as the file writes them.</summary>
public sealed record GrpcMembers(ValueList<GrpcField> Fields, ValueList<string> Reserved)
{
    /// <summary>The fields a page shows of a message at most.</summary>
    private const int Most = 1000;

    public IEnumerable<GrpcField> Shown() => Fields.Take(Most);

    public int LeftOut() => Math.Max(0, Fields.Count - Most);
}
