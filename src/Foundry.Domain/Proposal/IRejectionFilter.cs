namespace Foundry.Domain.Proposal;

/// <summary>
/// Takes the examples of rejected items out of the files a proposal delivers (E1.5, E1.13): a rejected example never
/// leaves Foundry. The files are text to the domain; an adapter knows their format.
/// </summary>
/// <remarks>
/// Kept in Domain on purpose: the proposal receives the filter as a parameter, and Domain cannot reference Application, so a port declared there could not be named
/// by an aggregate method.
/// </remarks>
public interface IRejectionFilter
{
    ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected);

    /// <summary>The same for the files of a delivery, some of which may be written from the examples kept and their contract.</summary>
    ProposedFiles WithoutRejected(ProposedDelivery proposed, IReadOnlyList<ReviewItemKey> rejected) => WithoutRejected(proposed.Files(), rejected);
}
