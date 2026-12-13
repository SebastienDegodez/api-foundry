namespace Foundry.Domain.Proposal;

/// <summary>
/// An example a merged pull request delivered, and when it merged (FR-102, FR-104): « livré » means merged, never opened nor
/// closed without a merge.
/// </summary>
public sealed record MergedExample(ExamplePullRequestOpened Opened, DateTimeOffset MergedAt)
{
    /// <summary>
    /// The last merged delivery of each example (its API version, operation and name), whatever the team space that
    /// delivered it: an example a later pull request delivered again reads as that one delivered it.
    /// </summary>
    public static IReadOnlyList<MergedExample> LastOfEach(IEnumerable<MergedExample> merged)
    {
        return [.. merged.GroupBy(delivery => delivery.Opened.Example.Subject).Select(deliveries => deliveries.MaxBy(delivery => delivery.MergedAt)!)];
    }
}
