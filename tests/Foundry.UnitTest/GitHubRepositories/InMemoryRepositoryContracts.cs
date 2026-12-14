using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.GitHubRepositories;

/// <summary>
/// In-memory double of the gateway to the git repositories: the files a scenario put on a branch. The GitHub adapter is
/// proven against GitHub simulated by Microcks in a container by the entry point's integration tests (§11 Tests).
/// </summary>
internal sealed class InMemoryRepositoryContracts : IRepositoryContractsGateway
{
    public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(ContractAt(location));

    private readonly Dictionary<ContractLocation, ContractDocument> files = [];

    /// <summary>How many reads the repositories received.</summary>
    public int Reads { get; private set; }

    public void Put(ContractLocation location, ContractDocument contract) => files[location] = contract;

    public ContractDocument? ContractAt(ContractLocation location)
    {
        Reads++;
        return files.GetValueOrDefault(location);
    }
}
