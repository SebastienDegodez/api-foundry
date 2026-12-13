namespace Foundry.Domain.Proposal;

/// <summary>
/// What an example was designed as (FR-104): the technique that produced it, as text (<c>declared-error</c>), and the status
/// of the response its APIExamples file gives it (<c>422</c>); none when the file tells none or the journal line was written
/// before the status was kept.
/// </summary>
public sealed record ExampleDesign(string Technique, string? Status);
