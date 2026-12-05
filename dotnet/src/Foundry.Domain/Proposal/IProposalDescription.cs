namespace Foundry.Domain.Proposal;

/// <summary>
/// What a proposal tells about itself to whoever reads it (a read model, a test): the proposal answers through these
/// calls instead of exposing its state. Every call is optional to listen to.
/// </summary>
/// <remarks>
/// Kept in Domain on purpose: the proposal tells about itself to the description it receives as a parameter, and Domain cannot reference Application, so a port declared there could not be named
/// by an aggregate method.
/// </remarks>
public interface IProposalDescription
{
    void IdentifiedBy(ProposalId id)
    {
    }

    void Content(ProposedContent content)
    {
    }

    void Contract(SourceContract contract)
    {
    }

    void Item(ReviewItemKey key, Provenance provenance, Decision decision)
    {
    }

    void Notes(IReadOnlyList<ProposalNote> notes)
    {
    }

    void Pending(int count)
    {
    }

    void Approved(bool approved)
    {
    }

    void Notice(Notice notice)
    {
    }

    void Change(ReviewItemKey key, Severity severity)
    {
    }

    void PullRequestText(PullRequestText text)
    {
    }

    void ApprovedPullRequestText(PullRequestText text)
    {
    }
}
