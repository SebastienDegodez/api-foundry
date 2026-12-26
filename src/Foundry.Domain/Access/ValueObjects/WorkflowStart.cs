namespace Foundry.Domain.Access;

/// <summary>What started a run, as its forge signed it: the git reference (<c>refs/heads/main</c>) and the event (<c>push</c>) (EP-007).</summary>
public sealed record WorkflowStart(string Reference, string Event)
{
    /// <summary>The events nobody causes on a branch without the right to write to it, or that run what the branch holds on its own schedule.</summary>
    private static readonly string[] Trusted = ["push", "schedule", "workflow_dispatch", "repository_dispatch"];

    private const string Branches = "refs/heads/";

    /// <summary>
    /// Whether the team of the repository started it on a branch: neither a tag, nor an event that whoever opens a pull request or writes a comment
    /// causes there (<c>pull_request_target</c>, <c>workflow_run</c>, <c>issue_comment</c>).
    /// </summary>
    internal bool IsOfItsTeam() => Reference.StartsWith(Branches, StringComparison.Ordinal) && Trusted.Contains(Event);

    /// <summary>Whether the team of the repository started it on this branch, and no other.</summary>
    internal bool IsTrustedOn(string branch) => IsOfItsTeam() && Reference == Branches + branch;
}
