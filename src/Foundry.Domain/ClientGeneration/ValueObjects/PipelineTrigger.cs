namespace Foundry.Domain.ClientGeneration;

/// <summary>What started a run of the CI of a repository, as its forge signs it: the git reference (<c>refs/heads/main</c>) and the event (<c>schedule</c>) (EP-007).</summary>
public sealed record PipelineTrigger(string Reference, string Event)
{
    /// <summary>The events the workflow of an SDK repository starts on: the one Foundry sends, the nightly check, a person by hand.</summary>
    private static readonly string[] Regenerations = ["repository_dispatch", "schedule", "workflow_dispatch"];

    /// <summary>
    /// Whether it is the regeneration of this branch that runs: neither another branch, nor a tag of the same name, nor any
    /// other event, which someone who merges nothing may cause on that branch (<c>pull_request_target</c>, <c>issue_comment</c>).
    /// </summary>
    internal bool RegeneratesOn(string branch) => Reference == "refs/heads/" + branch && Regenerations.Contains(Event);
}
