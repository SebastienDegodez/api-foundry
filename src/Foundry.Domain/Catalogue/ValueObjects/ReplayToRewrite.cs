namespace Foundry.Domain.Catalogue;

/// <summary>
/// A replay whose version was proposed again before its merge, with another shape (Q2): the replay, and what it writes from
/// now, the examples of its pull request to write again.
/// </summary>
public sealed record ReplayToRewrite(VersionReplay Replay, ReplaySource Source);
