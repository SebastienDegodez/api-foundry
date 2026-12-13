namespace Foundry.Domain.Catalogue;

/// <summary>
/// The person who reviewed an example and when (none when the team's rule accepted it), and when its pull request merged.
/// </summary>
public sealed record ExampleEndorsement(ExampleReviewer? Reviewer, DateTimeOffset DeliveredAt);
