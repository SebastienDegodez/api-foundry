using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.GitHubRepositories;

/// <summary>
/// In-memory double of the gateway to the git repositories: the files a scenario put on a branch. The GitHub adapter is
/// proven against GitHub simulated by Microcks in a container by the entry point's integration tests (§11 Tests).
/// Port of InMemoryRepositoryContracts.java.
/// </summary>
internal sealed class InMemoryRepositoryContracts : IRepositoryContractsGateway
{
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
