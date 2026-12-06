namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Published record: a file of the team folder as it is and as an edit revises it (E5.3); its repository path
/// (<c>.foundry/config.yaml</c>) and both texts.
/// </summary>
public sealed record TeamFolderRevision(string Path, string Current, string Revised);
