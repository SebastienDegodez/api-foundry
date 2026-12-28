using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The folder where the team that owns an API writes its guides: <c>guides</c>, beside its contract, on the branch, the tag or the
/// commit Microcks imports that contract from; none named, the default branch.
/// </summary>
public sealed record GuideFolder(RepositoryName Repository, string Path, string? Revision);
