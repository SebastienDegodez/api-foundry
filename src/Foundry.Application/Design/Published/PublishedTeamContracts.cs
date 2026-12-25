using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published language: the contracts a team space may audit, the sources that did not answer (<c>microcks</c>, <c>git</c>),
/// the repository the team declared, if any, and the APIs an administrator assigned, which tell the owner of a contract of the
/// repository once it is read (A4.1).
/// </summary>
public sealed record PublishedTeamContracts(IReadOnlyList<PublishedTeamContract> Contracts, IReadOnlyList<string> Unreached, RepositoryName? Repository, AssignedApis Assigned);
