namespace Foundry.Application.Languages;

/// <summary>A file a proposal would deliver, as a reviewer reads it.</summary>
public sealed record ProposedFileViewModel(string Path, string Content);
