namespace Foundry.Application.Shared.Design;

/// <summary>A pull request open on a repository: its number, its address on the forge and its head commit (FR-301).</summary>
public sealed record OpenPullRequest(int Number, Uri Address, string Head);
