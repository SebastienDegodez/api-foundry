namespace Foundry.Domain.Proposal;

/// <summary>What an item changes: its provenance and its severity (E1.20).</summary>
internal sealed record ProposedChange(Provenance Provenance, Severity Severity)
{
    internal ProposedChange Corrected(Correction correction)
    {
        return new ProposedChange(Provenance.Corrected(correction), Severity);
    }
}
