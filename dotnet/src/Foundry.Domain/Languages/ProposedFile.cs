namespace Foundry.Domain.Languages;

/// <summary>A file a proposal would deliver: its repository path and its content.</summary>
public sealed record ProposedFile(string Path, string Content);
