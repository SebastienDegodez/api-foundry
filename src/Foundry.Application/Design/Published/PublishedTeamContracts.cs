using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published language: the contracts a team space may audit, the sources that did not answer (<c>microcks</c>, <c>git</c>),
/// and the repository the team declared, if any.
/// </summary>
public sealed record PublishedTeamContracts(IReadOnlyList<PublishedTeamContract> Contracts, IReadOnlyList<string> Unreached, RepositoryName? Repository);
