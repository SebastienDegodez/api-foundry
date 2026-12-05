namespace Foundry.Domain.Design;

/// <summary>
/// The sessions that start with the same operation (E3.1): the sequence most of them follow, proposed as a workflow,
/// and the others.
/// </summary>
public sealed record Journey(ObservedSequence Proposed, JourneyVariants Variants)
{
    /// <summary>
    /// Whether no session of its proposed sequence carries the header, only trace ids correlate them: a trace covers one
    /// call and its sub-calls, the workflow needs review (§14 H9).
    /// </summary>
    public bool NeedsReview() => Proposed.Tally.Header == 0;
}
