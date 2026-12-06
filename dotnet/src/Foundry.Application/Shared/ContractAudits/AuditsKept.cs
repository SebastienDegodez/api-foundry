using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>The audits kept for a team space, and the repository its git audits were read from.</summary>
public sealed record AuditsKept(IReadOnlyList<ContractAudited> Audits, RepositoryName? ReadFrom);
