using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published language: the file of a repository a Microcks importer reads the main artifact of an API from (EP-007): its path,
/// and the branch, the tag or the commit its address names; none when it names none, the default branch then.
/// </summary>
public sealed record PublishedContractFile(RepositoryName Repository, string Path, string? Revision);
