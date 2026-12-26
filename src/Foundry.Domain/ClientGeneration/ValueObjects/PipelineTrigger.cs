namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What started a run of the CI of a repository, as its forge signs it: the git reference (<c>refs/heads/main</c>), then the event or the pipeline
/// (EP-007).
/// </summary>
public sealed record PipelineTrigger(string Reference, RunStart Start)
{
    /// <summary>The trigger of a run of GitHub, whose tokens tell the event.</summary>
    public PipelineTrigger(string reference, string? started)
        : this(reference, new RunStart(started, null))
    {
    }

    /// <summary>
    /// The trigger of a run of Azure DevOps, whose tokens tell the pipeline and no event: a run for a pull request is on a reference of its own
    /// (<c>refs/pull/7/merge</c>), never on a branch.
    /// </summary>
    public static PipelineTrigger OfPipeline(string reference, string pipeline) => new(reference, new RunStart(null, pipeline));

    /// <summary>
    /// Whether it is the regeneration of this branch that runs: neither another branch, nor a tag of the same name, nor any
    /// other event, which someone who merges nothing may cause on that branch (<c>pull_request_target</c>, <c>issue_comment</c>), nor any other pipeline.
    /// </summary>
    internal bool RegeneratesOn(RegenerationBranch branch) => Reference == "refs/heads/" + branch.Name && Start.Regenerates(branch.Pipeline);
}
