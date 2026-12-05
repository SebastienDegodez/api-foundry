namespace Foundry.Domain.Proposal;

/// <summary>A file a proposal delivers: its repository path and its content as text.</summary>
public sealed record ProposedFile(string Path, string Content);
