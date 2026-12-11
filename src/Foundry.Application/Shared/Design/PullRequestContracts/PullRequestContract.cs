namespace Foundry.Application.Shared.Design;

/// <summary>A file a pull request changes, read at its head commit: its path in the repository and its text (FR-301).</summary>
public sealed record PullRequestContract(string Path, string Content);
