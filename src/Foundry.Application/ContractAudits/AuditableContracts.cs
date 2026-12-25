using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The contracts a team space may audit, as Contract governance reads them (§11 Isolation): those imported into Microcks and
/// those of the repository the team declared, the sources that did not answer named, and the repository the git contracts
/// were read from, if any. Its own records: no type of Test design reaches this context, the adapter that reads Test design's
/// published answer translates it into these. A contract of the repository carries the owner of the repository:
/// <see cref="Admit"/> tells who may audit it once its API is known.
/// </summary>
public sealed record AuditableContracts(IReadOnlyList<AuditableContract> Contracts, IReadOnlyList<string> Unreached, RepositoryName? Repository, AssignedApis Assigned)
{
    /// <summary>Whether this team space may audit this contract, which describes this API: the space it is assigned to, else those its owner admits (A4.1).</summary>
    internal bool Admit(TeamSpaceId space, AuditableContract contract, ApiName api) => Assigned.OwnerOf(api, contract.Owner).Admits(space);
}
