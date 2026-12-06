namespace Foundry.Application.Shared.Proposal;

/// <summary>Published record: what a check found, its reason (<c>UnknownProperty</c>), the file's path and the detail (<c>comment</c>).</summary>
public sealed record CheckIssue(string Reason, string Path, string Detail);
