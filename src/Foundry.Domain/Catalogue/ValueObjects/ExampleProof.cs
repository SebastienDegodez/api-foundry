namespace Foundry.Domain.Catalogue;

/// <summary>
/// What vouches for an example (FR-104): who endorsed it, a person or the team's rule, and when it was delivered, then its
/// last test in Microcks, none when no test replayed it (EP-001-S13).
/// </summary>
public sealed record ExampleProof(ExampleEndorsement Endorsement, ExampleReplay? Replay);
