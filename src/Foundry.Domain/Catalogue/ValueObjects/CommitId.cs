namespace Foundry.Domain.Catalogue;

/// <summary>A commit of a repository, as its forge names it: the head commit of a pull request (FR-301).</summary>
public sealed record CommitId(string Text);
