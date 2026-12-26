namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What started a run of the CI of a repository, as its forge signs it: the git reference (<c>refs/heads/main</c>) and the event (<c>schedule</c>)
/// (EP-007); no event at all for a forge whose tokens never tell it (<see cref="OnReference"/>).
/// </summary>
public sealed record PipelineTrigger(string Reference, string? Event)
{
    /// <summary>The events the workflow of an SDK repository starts on: the one Foundry sends, the nightly check, a person by hand.</summary>
    private static readonly string[] Regenerations = ["repository_dispatch", "schedule", "workflow_dispatch"];

    /// <summary>
    /// The trigger of a run of Azure DevOps, whose tokens tell the reference alone: a run for a pull request is on a reference of its own
    /// (<c>refs/pull/7/merge</c>), never on a branch.
    /// </summary>
    public static PipelineTrigger OnReference(string reference) => new(reference, null);

    /// <summary>
    /// Whether it is the regeneration of this branch that runs: neither another branch, nor a tag of the same name, nor any
    /// other event, which someone who merges nothing may cause on that branch (<c>pull_request_target</c>, <c>issue_comment</c>). A forge that tells no event is believed on its reference alone.
    /// </summary>
    internal bool RegeneratesOn(string branch) => Reference == "refs/heads/" + branch && (Event is null || Regenerations.Contains(Event));
}
