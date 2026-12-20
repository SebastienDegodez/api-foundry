namespace Foundry.Domain.Catalogue;

/// <summary>
/// What the pass of the catalogue tells of the divergences of an API beyond their counts (FR-102): the same divergences
/// operation by operation (EP-001-S24), and those no team accepted, each dated by the hour the pass first saw it
/// (EP-001-S21).
/// </summary>
public sealed record DivergenceDetail(OperationDivergences Operations, SeenDivergences Seen)
{
    /// <summary>No operation counted and no divergence seen.</summary>
    public static DivergenceDetail None { get; } = new(OperationDivergences.None, SeenDivergences.None);
}
