using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Listens to what a proposal tells about itself and builds the description of its pull request: its changes grouped by
/// severity, breaking first (E1.20), and the text a person wrote or the approval froze, if any (E1.10). It counts and
/// lists only what is delivered: a rejected item is left out (E1.13).
/// </summary>
internal sealed class PullRequestDescriptionBuilder : IProposalDescription
{
    private readonly Dictionary<Severity, List<ReviewItemKey>> changes = [];
    private readonly HashSet<ReviewItemKey> delivered = [];
    private ProposalId? proposalId;
    private ProposedContent? content;
    private PullRequestText? fixedText;

    public void IdentifiedBy(ProposalId id)
    {
        proposalId = id;
    }

    public void Content(ProposedContent proposedContent)
    {
        content = proposedContent;
    }

    /// <summary>A rejected item is not delivered: its examples never leave Foundry (E1.13).</summary>
    public void Item(ReviewItemKey key, Provenance provenance, Decision decision)
    {
        if (decision != Decision.Rejected)
        {
            delivered.Add(key);
        }
    }

    public void Change(ReviewItemKey key, Severity severity)
    {
        if (delivered.Contains(key))
        {
            if (!changes.TryGetValue(severity, out var keys))
            {
                keys = [];
                changes[severity] = keys;
            }

            keys.Add(key);
        }
    }

    public void PullRequestText(PullRequestText text)
    {
        fixedText = text;
    }

    public void ApprovedPullRequestText(PullRequestText text)
    {
        fixedText = text;
    }

    /// <summary>The text Foundry writes from the content, whatever a person edited.</summary>
    internal PullRequestText Generated(Language language, IPullRequestWording wording, ReviewPage reviewPage)
    {
        return PullRequestMarkdown.Write(proposalId!, Described(), language, wording, reviewPage);
    }

    internal PullRequestDescription Build(Language language, IPullRequestWording wording, ReviewPage reviewPage)
    {
        return new PullRequestDescription(language, Described(), fixedText ?? Generated(language, wording, reviewPage),
            fixedText is not null);
    }

    private PullRequestDescription.Described Described()
    {
        return new PullRequestDescription.Described(content!.Subject,
            content.Files().Select(file => file.Path).ToValueList(), delivered.Count,
            Enum.GetValues<Severity>().Where(changes.ContainsKey)
                .Select(severity => new PullRequestDescription.SeverityGroup(severity, changes[severity].ToValueList()))
                .ToValueList());
    }
}
