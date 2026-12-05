using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>The contracts found for a team space, the sources that did not answer, and the repository read (if any).</summary>
public sealed record TeamContracts(IReadOnlyList<TeamContract> Contracts, IReadOnlyList<string> Unreached, RepositoryName? Repository);
