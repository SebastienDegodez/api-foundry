using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.Design;

/// <summary>
/// <c>RetrieveRepositoryContract</c> answers the contract file a branch holds, and refuses a file the repository does not
/// hold, naming its location, so that the entry point says which path, branch and repository (E1.1,
/// <c>RepositoryContractNotFound</c>).
/// </summary>
public sealed class RetrieveRepositoryContractTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ContractLocation OpenApi = ContractLocation.Of(Forge.GitHub, "payments/order-api", "main", "openapi.yaml");
    private static readonly ContractDocument OrderContract = new("openapi.yaml", "openapi: 3.0.3");

    private static readonly ITeamRepositoryReads PaymentsOnly = AdminBindings.DeclaredAndBound(AdminBindings.Settings(teamSpace =>
        new AllowedRepositories(Payments.Equals(teamSpace) ? new[] { OpenApi.Branch.Repository } : [])));

    private static readonly RetrieveRepositoryContractUseCase Retrieve = new(new Repositories(OpenApi, OrderContract), PaymentsOnly);

    private sealed class Repositories(ContractLocation location, ContractDocument document) : IRepositoryContractsGateway
    {
        public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractAt(location));

        public ContractDocument? ContractAt(ContractLocation asked) => location.Equals(asked) ? document : null;
    }

    private sealed class Recording(List<ContractLocation> asked, ContractDocument document) : IRepositoryContractsGateway
    {
        public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractAt(location));

        public ContractDocument? ContractAt(ContractLocation location)
        {
            asked.Add(location);
            return document;
        }
    }
}
