namespace Foundry.Domain.Proposal;

/// <summary>
/// Writes a correction into the example of a review item (E5.1). The files are text to the domain; an adapter knows
/// their format.
/// </summary>
public interface IExampleCorrector
{
    ProposedFiles Corrected(ProposedFiles files, ReviewItemKey key, Correction correction);
}
