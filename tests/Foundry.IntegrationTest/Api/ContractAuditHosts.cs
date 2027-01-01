using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The host of the audit routes (EP-014-S05) as it runs, the test team folders and their audit rules on disk, the audits
/// and the contract changes journal on disk in a folder of its own, with doubles for the outside services: Microcks
/// holds Order API 1.3 (four defects) and Payment API 2.1 (none), imported from <c>payments/order-api</c> and
/// <c>claims/claims-api</c>; GitHub's <c>payments/order-api</c> holds the same Order API at <c>openapi.yaml</c> on
/// <c>main</c>, and every team space's settings allow it; the forge opens pull request 43.
/// </summary>
public sealed class ContractAuditHost : TeamSpaceHost
{
    public const string PullRequest = "https://github.com/payments/order-api/pull/43";

    private static readonly string OrderApi = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Cli", "reference", "order-api-1.3-audit", "order-api.yaml"));

    private static readonly string PaymentApi = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Cli", "reference", "payment-api-2.1-audit", "payment-api.yaml"));

    /// <summary>What <c>openapi.yaml</c> holds on <c>main</c>: a test pushes a line onto it to change it under a preview.</summary>
    public string RepositoryContract { get; set; } = OrderApi;

    /// <summary>When set, Microcks does not answer.</summary>
    public bool MicrocksDown { get; set; }

    /// <summary>When set, Microcks also serves a gRPC service of <c>payments/order-api</c>.</summary>
    public bool ServesGrpc { get; set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IMicrocksContractsGateway>(new Microcks(this));
            var repository = new Repository(this);
            services.AddSingleton<IRepositoryContractsGateway>(repository);
            services.AddSingleton<IRepositoryContractFilesGateway>(repository);
            services.AddSingleton<ITeamRepositoriesGateway, NamedRepositories>();
            services.AddSingleton<IPullRequestForgeGateway, OpeningForge>();
        });
    }

    private sealed class Microcks(ContractAuditHost host) : IMicrocksContractsGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractOf(api));

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(host.ServesGrpc ? [.. ImportedApis(), Refunds] : ImportedApis());

        private static readonly ImportedApi Refunds =
            new(ApiIdentity.Of("Refunds", "v1"), [new RepositoryName(Forge.GitHub, "payments/order-api")], [], []) { Protocol = ImportedApiProtocol.Grpc };

        private static readonly ApiIdentity Order = ApiIdentity.Of("Order API", "1.3");
        private static readonly ApiIdentity Payment = ApiIdentity.Of("Payment API", "2.1");

        /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>

        public IReadOnlyList<ImportedApi> ImportedApis() => host.MicrocksDown
            ? throw new MicrocksUnavailableException()
            :
            [
                new(Order, [new RepositoryName(Forge.GitHub, "payments/order-api")], [], []),
                new(Payment, [new RepositoryName(Forge.GitHub, "claims/claims-api")], [], []),
            ];

        public static ContractDocument? ContractOf(ApiIdentity api) =>
            api == Order ? new ContractDocument("Order API-1.3.yaml", OrderApi)
            : api == Payment ? new ContractDocument("Payment API-2.1.yaml", PaymentApi)
            : null;
    }

    private sealed class Repository(ContractAuditHost host) : IRepositoryContractsGateway, IRepositoryContractFilesGateway
    {
        public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractAt(location));

        public ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
            ValueTask.FromResult<RepositoryFiles?>(FilesOn(branch));

        private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "payments/order-api");

        public ContractDocument? ContractAt(ContractLocation location) =>
            location.Branch.Repository == OrderRepository && location.Path.Value == "openapi.yaml" ? new ContractDocument("openapi.yaml", host.RepositoryContract) : null;

        public static RepositoryFiles? FilesOn(RepositoryBranch branch) =>
            branch.Repository == OrderRepository ? new RepositoryFiles(["README.md", "openapi.yaml"], false) : null;
    }

    /// <summary>Every team space's settings name <c>payments/order-api</c> on GitHub.</summary>
    private sealed class NamedRepositories : ITeamRepositoriesGateway
    {
        public ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new AllowedRepositories([new RepositoryName(Forge.GitHub, "payments/order-api")]));
    }

    /// <summary>The forge opens pull request 43 of its base repository on the branch Foundry chose.</summary>
    private sealed class OpeningForge : IPullRequestForgeGateway
    {
        public ValueTask<Uri?> AddressOfAsync(Foundry.Domain.SharedKernel.RepositoryName repository, Foundry.Domain.SharedKernel.BranchName head, CancellationToken cancellationToken) =>
            ValueTask.FromResult<Uri?>(null);

        public ValueTask<OpenedPullRequest> OpenAsync(PullRequestDelivery delivery, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new OpenedPullRequest(new Uri(PullRequest), delivery.Branches.Head, new PullRequestPin("7", new MergeCommit("abc123"))));

    }
}
