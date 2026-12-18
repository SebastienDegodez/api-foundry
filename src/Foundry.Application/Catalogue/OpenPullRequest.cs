namespace Foundry.Application.Catalogue;

/// <summary>
/// A pull request open on a repository: its number, its address on the forge and its head commit (FR-301), and the branch it
/// targets (FR-302), empty when the forge does not tell it.
/// </summary>
public sealed record OpenPullRequest(int Number, Uri Address, string Head, string Base = "");
