namespace Foundry.Domain.Proposal;

/// <summary>What was submitted for a decision: the item's key and its change.</summary>
internal sealed record ProposedItem(ReviewItemKey Key, ProposedChange Change)
{
    internal bool IsIdentifiedBy(ReviewItemKey other)
    {
        return Key.Equals(other);
    }

    internal bool SharesKeyWith(ProposedItem other)
    {
        return Key.Equals(other.Key);
    }

    internal ProposedItem Corrected(Correction correction)
    {
        return new ProposedItem(Key, Change.Corrected(correction));
    }

    internal DecisionReason ReasonFor(Correction correction)
    {
        return correction.ReasonFrom(Change.Provenance.Traced());
    }

    internal void RequireTraced(CorrectedPath path)
    {
        path.TracedIn(Change.Provenance.Traced());
    }

    internal ExampleProduction Production()
    {
        return Change.Provenance.Production();
    }

    internal void DescribeTo(IProposalDescription description, Decision decision)
    {
        description.Item(Key, Change.Provenance, decision);
        description.Change(Key, Change.Severity);
    }

    internal void RecordTo(IProposalRecording recording, Decision decision)
    {
        recording.Item(Key, Change.Provenance, Change.Severity, decision);
    }
}
