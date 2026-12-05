namespace Foundry.Domain.Proposal;

/// <summary>
/// Takes the examples of rejected items out of the files a proposal delivers (E1.5, E1.13): a rejected example never
/// leaves Foundry. The files are text to the domain; an adapter knows their format.
/// </summary>
public interface IRejectionFilter
{
    ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected);
}
