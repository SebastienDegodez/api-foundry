namespace Foundry.Domain.Catalogue;

/// <summary>A replay kept and the name of its replay test, <c>rejeu-</c> and the version in force (FR-302, Q4).</summary>
public sealed record ReplayUnderTest(VersionReplay Replay, string Test);
