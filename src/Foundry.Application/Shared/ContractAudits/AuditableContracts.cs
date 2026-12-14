using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// The contracts a team space may audit, as Contract governance reads them (§11 Isolation): those imported into Microcks and
/// those of the repository the team declared, the sources that did not answer named, and the repository the git contracts
/// were read from, if any. Its own records: no type of Test design reaches this context, the adapter that reads Test design's
/// published answer translates it into these.
/// </summary>
public sealed record AuditableContracts(IReadOnlyList<AuditableContract> Contracts, IReadOnlyList<string> Unreached, RepositoryName? Repository);
