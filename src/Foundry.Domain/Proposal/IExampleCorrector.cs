namespace Foundry.Domain.Proposal;

/// <summary>
/// Writes a correction into the example of a review item (E5.1). The files are text to the domain; an adapter knows
/// their format.
/// </summary>
/// <remarks>
/// Kept in Domain on purpose: the proposal receives the corrector as a parameter, and Domain cannot reference Application, so a port declared there could not be named
/// by an aggregate method.
/// </remarks>
public interface IExampleCorrector
{
    ProposedFiles Corrected(ProposedFiles files, ReviewItemKey key, Correction correction);
}
