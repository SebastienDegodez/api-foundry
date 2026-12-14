namespace Foundry.Application.Proposal.Published;

/// <summary>Published record: a file submitted for review, its repository path and content.</summary>
public sealed record SubmittedFile(string Path, string Content);
