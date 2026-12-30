using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.GitHub;

namespace Foundry.UnitTest.Forges;

/// <summary>The files of a pull request read as a contract that may propose a version, the same on both forges.</summary>
public sealed class ProposedContractFilesTest
{
    [Theory]
    [InlineData("contracts/acme-payments.yaml", true)]
    [InlineData("orders-events.yml", true)]
    [InlineData("openapi.JSON", true)]
    [InlineData("films-graph.graphql", true)]
    [InlineData("films-graph.graphqls", true)]
    [InlineData("films-graph.gql", true)]
    [InlineData("protos/acme/payments/v1/refund.proto", true)]
    [InlineData("README.md", false)]
    [InlineData("graphql", false)]
    [InlineData("proto", false)]
    public void A_contract_is_known_by_the_extension_of_its_file(string file, bool read)
    {
        Assert.Equal(read, GitHubOpenPullRequests.IsContract(file));
        Assert.Equal(read, AzureDevOpsOpenPullRequests.IsContract(file));
    }
}
