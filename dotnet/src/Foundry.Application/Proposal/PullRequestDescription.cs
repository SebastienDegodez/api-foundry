using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model of a pull request description (E1.10, E1.20, E1.21): the team space's language, what it describes, and its
/// text: written by Foundry from that content, or the text a person edited, or the one frozen at approval. This text is
/// what a pull request carries.
/// </summary>
/// <param name="Edited">Whether the text is no longer written from the content: a person edited it, or the approval froze it.</param>
public sealed record PullRequestDescription(Language Language, PullRequestDescription.Described Content, PullRequestText Text, bool Edited)
{
    /// <summary>
    /// What the description tells: the subject, the repository paths of the files that would leave, the number of
    /// examples delivered and their changes grouped by severity, breaking first; a rejected item is left out (E1.13).
    /// </summary>
    public sealed record Described(ProposalSubject Subject, ValueList<string> FilePaths, int ItemCount, ValueList<SeverityGroup> Groups);

    /// <summary>The changes of one severity, in proposal order (E1.20).</summary>
    public sealed record SeverityGroup(Severity Severity, ValueList<ReviewItemKey> Changes);

    public ProposalSubject Subject => Content.Subject;

    public ValueList<string> FilePaths => Content.FilePaths;

    public int ItemCount => Content.ItemCount;

    public ValueList<SeverityGroup> Groups => Content.Groups;
}
