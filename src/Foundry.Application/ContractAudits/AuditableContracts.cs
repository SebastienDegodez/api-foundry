using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The contracts a team space may audit, as Contract governance reads them (§11 Isolation): those imported into Microcks and
/// those of the repository the team declared, the sources that did not answer named, and the repository the git contracts
/// were read from, if any. Its own records: no type of Test design reaches this context, the adapter that reads Test design's
/// published answer translates it into these. A contract of the repository carries the owner of the repository,
/// and an assignment gives the API without its repository (A4.1): a team space reads the contracts <see cref="AdmittedTo"/> it, but those whose
/// API is assigned elsewhere, which only reading them tells.
/// </summary>
public sealed record AuditableContracts(IReadOnlyList<AuditableContract> Contracts, IReadOnlyList<string> Unreached, RepositoryName? Repository, AssignedApis Assigned)
{
    /// <summary>The contracts whose owner, told before any is read, admits this team space.</summary>
    internal IEnumerable<AuditableContract> AdmittedTo(TeamSpaceId space) => Contracts.Where(contract => contract.Owner.Admits(space));
}
