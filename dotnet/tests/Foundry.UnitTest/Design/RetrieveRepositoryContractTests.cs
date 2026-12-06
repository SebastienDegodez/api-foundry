using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.TeamContext;

namespace Foundry.UnitTest.Design;

/// <summary>
/// <c>RetrieveRepositoryContract</c> answers the contract file a branch holds, and refuses a file the repository does not
/// hold, naming its location, so that the entry point says which path, branch and repository (E1.1,
/// <c>RepositoryContractNotFound</c>). Port of RetrieveRepositoryContractTest.java.
/// </summary>
public sealed class RetrieveRepositoryContractTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ContractLocation OpenApi = ContractLocation.Of(Forge.GitHub, "payments/order-api", "main", "openapi.yaml");
    private static readonly ContractDocument OrderContract = new("openapi.yaml", "openapi: 3.0.3");

    private static readonly RepositoryAccess PaymentsOnly = AdminBindings.DeclaredAndBound(AdminBindings.Settings(teamSpace =>
        new AllowedRepositories(Payments.Equals(teamSpace) ? new[] { OpenApi.Branch.Repository } : [])));

    private static readonly RetrieveRepositoryContractUseCase Retrieve = new(new Repositories(OpenApi, OrderContract), PaymentsOnly);

    [Fact]
    public void ARepositoryTheTeamSpaceDoesNotAllowIsRefusedAsAnAbsentFileWithoutAskingTheForge()
    {
        var asked = new List<ContractLocation>();
        var retrieve = new RetrieveRepositoryContractUseCase(new Recording(asked, OrderContract), PaymentsOnly);

        var refusal = Assert.Throws<RepositoryContractNotFoundException>(() =>
            retrieve.Handle(new RetrieveRepositoryContractQuery(new TeamSpaceId("claims-team"), OpenApi)));

        Assert.Equal(OpenApi, refusal.Location);
        Assert.Empty(asked);
    }

    [Fact]
    public void AFileTheBranchDoesNotHoldIsRefusedWithItsLocation()
    {
        var absent = ContractLocation.Of(Forge.GitHub, "payments/order-api", "main", "absent.yaml");

        var refusal = Assert.Throws<RepositoryContractNotFoundException>(() =>
            Retrieve.Handle(new RetrieveRepositoryContractQuery(Payments, absent)));

        Assert.Equal(absent, refusal.Location);
    }

    private sealed class Repositories(ContractLocation location, ContractDocument document) : IRepositoryContractsGateway
    {
        public ContractDocument? ContractAt(ContractLocation asked) => location.Equals(asked) ? document : null;
    }

    private sealed class Recording(List<ContractLocation> asked, ContractDocument document) : IRepositoryContractsGateway
    {
        public ContractDocument? ContractAt(ContractLocation location)
        {
            asked.Add(location);
            return document;
        }
    }
}
