using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>A contract read on the main branch of the team's declared repository: its text and that repository (E1.9, E2.4).</summary>
public sealed record RepositoryContract(string Content, RepositoryName Repository);
