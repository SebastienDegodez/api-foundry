namespace Foundry.Domain.ClientGeneration;

/// <summary>What started a run of the CI of a repository, as its forge signs it: the git reference (<c>refs/heads/main</c>) and the event (<c>schedule</c>) (EP-007).</summary>
public sealed record PipelineTrigger(string Reference, string Event)
{
    private const string PullRequest = "pull_request";

    /// <summary>
    /// Whether it is the code of this branch that runs: neither another branch, nor a tag of the same name, nor a pull request,
    /// one onto that branch included (<c>pull_request_target</c>), which may run code nobody merged.
    /// </summary>
    internal bool IsOnBranch(string branch) =>
        Reference == "refs/heads/" + branch && Event.Length > 0 && !Event.StartsWith(PullRequest, StringComparison.Ordinal);
}
