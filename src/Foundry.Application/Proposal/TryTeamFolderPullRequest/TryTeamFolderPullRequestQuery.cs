namespace Foundry.Application.Proposal;

/// <summary>Query: what opening this pull request would do, refused for the same reasons; nothing is opened nor written.</summary>
public sealed record TryTeamFolderPullRequestQuery(OpenTeamFolderPullRequestCommand Tried);
