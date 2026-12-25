using Foundry.UnitTest.ApiAssignments;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TrafficReception;

namespace Foundry.UnitTest.HarImport;

/// <summary>The hosts a team space's contracts are served at (E2.17), as Test design offers them to the HAR import.</summary>
public sealed class ServedHostsTests
{
    private static readonly TeamSpaceId Bakery = new("bakery-team");
    private static readonly ApiIdentity Pastry = ApiIdentity.Of("API Pastry", "2.0");
    private static readonly ContractDocument Contract = new("API Pastry-2.0.yaml", "contrat API Pastry 2.0 de Microcks");

    [Fact]
    public async Task ABlankServerUrlIsNoHostAndTheOthersAreStillListed()
    {
        var contracts = new InMemoryContracts();
        contracts.ImportApi(Pastry, Contract);
        var servers = new InMemoryContractServers();
        servers.ServeAt(Contract.Name, " ", "Api-Pastry.Preprod.Local");
        var teamContracts = new TeamContractSourcesReader(
            new OwnedApis(contracts, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(contracts)), new InMemoryContractReader(), Assigned.Nothing), contracts,
            new TeamDeclaredContractFiles(new TeamSpaceContracts(contracts)), contracts, contracts, contracts);

        var hosts = await new ServedHostsOfDesign(teamContracts, servers).ServedHostsOfAsync(Bakery, TestContext.Current.CancellationToken);

        Assert.Equal(["api-pastry.preprod.local"], hosts.Hosts);
    }
}
