using Foundry.Domain.Access;
using Foundry.Application.Access;
using Foundry.Application.Design;
using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractScores;
using Foundry.Application.Proposal;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Forges;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microcks.Testcontainers;
using Microcks.Testcontainers.Model;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The contract test of the HTTP API (EP-014): Microcks imports the HTTP API contract with the requests Microcks sends,
/// then tests the .NET host, started on a real port, with its OpenAPI schema runner, on the operations the host serves.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ApiContractTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Service = "Foundry HTTP API:reference";
    private const string ParityOrder = """{"id":"42","status":"PAID"}""";

    /// <summary>The key of the HTTP API contract audited in Microcks, as the examples of the audit routes name
    /// it.</summary>
    private const string AuditedContract = "microcks:Foundry HTTP API-reference.yaml";

    /// <summary>The proposals the examples of the proposal routes review, one per route that changes it.</summary>
    private static readonly string[] SeededProposals =
        ["parity-review", "parity-accept", "parity-reject", "parity-approval", "parity-archive", "parity-description"];

    [Fact]
    public async Task Microcks_finds_the_host_true_to_the_HTTP_API_contract_on_every_served_operation()
    {
        var operations = PortedOperations();
        using var host = new ApiContractHost(infrastructure.Microcks.GetHttpEndpoint().ToString());
        host.UseKestrel(infrastructure.HostPort);
        host.StartServer();
        foreach (var proposal in SeededProposals)
        {
            await Proposals.Seed(host.Services, proposal, Proposals.TeamSpace);
        }

        await Proposals.AcceptBoth(host.Services, "parity-approval");
        await Proposals.AcceptBoth(host.Services, "parity-archive");
        Proposals.ActAsAMember(host.Services);
        await host.Services.GetRequiredService<ApproveProposalUseCase>().HandleAsync(new ApproveProposalCommand(new ProposalId("parity-archive"), new TeamSpaceId(Proposals.TeamSpace)),
            TestContext.Current.CancellationToken);

        // The traffic the examples of the traffic routes read: one flow without contract.
        host.Export(Proposals.TeamSpace, "parity-orders", TrafficCall.Get("/orders/42", ParityOrder), TrafficCall.Get("/orders/43", ParityOrder));

        infrastructure.Microcks.ImportAsMainArtifact(ApiContract("foundry-api.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(ApiContract("foundry-api-examples.yaml"));
        // A4.2: it belongs to payments-team by the repository of its importer, so that its detail answers 200, and the examples of
        // the assignments assign it then withdraw it without taking that owner away.
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync("https://github.com/payments/order-api/raw/main/foundry-api.yaml", "Foundry HTTP API", "reference", cancellation: TestContext.Current.CancellationToken);
        // EP-014-S05: payments-team's audit of the HTTP API contract, read in Microcks, so that its findings, SARIF report
        // and correction preview answer 200 on the key the examples name.
        var audited = await host.Services.GetRequiredService<AuditContractsUseCase>().AuditAsync(new TeamSpaceId(Proposals.TeamSpace), TestContext.Current.CancellationToken);
        Assert.Contains(AuditedContract, audited.Contracts.Select(contract => contract.Key));
        // EP-001-S04: a pass of the catalogue once the HTTP API contract is imported, so that the page of that API and of
        // its operations answer 200 on the names the examples give.
        await host.Services.GetRequiredService<ProjectCatalogueUseCase>().HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await host.Services.GetRequiredService<ProjectApiOperationsUseCase>().HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
        // Its contract scored, so that its points answer 200.
        await host.Services.GetRequiredService<PlanScoringsUseCase>().HandleAsync(new PlanScoringsCommand(PassId.New()), TestContext.Current.CancellationToken);
        await ScoreContractsAsync(host);
        await host.Services.GetRequiredService<KeepContributionsUseCase>().HandleAsync(new KeepContributionsCommand(PassId.New()), TestContext.Current.CancellationToken);

        // A2.2: Karim administers payments-team, so that the preview of its settings answers 200.
        await host.Services.GetRequiredService<IRoleJournalGateway>().RecordAsync(new TeamSpaceId(Proposals.TeamSpace), new RoleDecisionId(Guid.NewGuid()),
            new RoleDecision(new RoleChange(GroupName.Named(Proposals.TeamSpace)!, new RoleReplacement(null, SpaceRole.Administrator)), new RoleTrace("Thomas", DateTimeOffset.UnixEpoch)),
            TestContext.Current.CancellationToken);

        // FR-603: a partner company declared, so that its export answers 200.
        await host.Services.GetRequiredService<IPartnerCompanyJournalGateway>().RecordAsync(new OrdinaryPartnerCompanyDecision(
            PartnerCompanyChange.Declaring(new FederatedCompany(
                PartnerCompany.Named("Norda Bank"), new PartnerFederation(PartnerIssuer.Of("https://id.nordabank.example"), PartnerAdministrator.Of("ana.silva@nordabank.example")))),
            new PartnerSignature(new PartnerDeclarationId(Guid.NewGuid()), new PartnerDecisionTrace(new PartnerDecider("Nadia"), DateTimeOffset.UnixEpoch))), TestContext.Current.CancellationToken);

        var result = await infrastructure.Microcks.TestEndpointAsync(new TestRequest
        {
            ServiceId = Service,
            RunnerType = TestRunnerType.OPEN_API_SCHEMA,
            TestEndpoint = $"http://host.testcontainers.internal:{infrastructure.HostPort}",
            FilteredOperations = operations,
            // One budget for the whole test: a second by operation, so that a loaded machine has the time to run them all.
            Timeout = TimeSpan.FromSeconds(operations.Count),
        }, TestContext.Current.CancellationToken);

        Assert.False(result.InProgress, $"Microcks has not finished testing the {operations.Count} operations within {operations.Count} s: too slow, not untrue to the contract.");
        Assert.True(result.Success, Report(result));
        Assert.Equal(operations.Order(StringComparer.Ordinal), result.TestCaseResults.Select(test => test.OperationName).Order(StringComparer.Ordinal));
    }

    /// <summary>The operations the host serves, one per line, comments and blank lines left out.</summary>
    internal static List<string> PortedOperations() =>
        [.. File.ReadAllLines(ApiContract("served-operations.txt"))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))];

    private static string ApiContract(string file) => Path.Combine(AppContext.BaseDirectory, "ApiContract", file);

    /// <summary>
    /// A pass of the scores. The shared Microcks also holds GitHub's official description once a class simulates that forge: its 11 MB
    /// are more than Foundry scores, which the pass throws once every other contract is scored, whatever the order of the classes.
    /// </summary>
    private static async Task ScoreContractsAsync(ApiContractHost host)
    {
        try
        {
            await host.Services.GetRequiredService<RunScoringsUseCase>().HandleAsync(new RunScoringsCommand(PassId.New()), TestContext.Current.CancellationToken);
        }
        catch (AggregateException tooLarge) when (tooLarge.InnerExceptions.All(unscored =>
            unscored is ContractNotScoredException && unscored.Message.Contains(GitHubSimulation.Service, StringComparison.Ordinal)))
        {
        }
    }

    private static string Report(Microcks.Testcontainers.Model.TestResult result)
    {
        var report = new StringBuilder();
        foreach (var test in result.TestCaseResults)
        {
            report.Append(test.OperationName).Append(": ").Append(test.Success ? "ok" : "failed");
            foreach (var step in test.TestStepResults ?? [])
            {
                report.Append(" | ").Append(step.RequestName).Append(' ').Append(step.Message);
            }

            report.AppendLine();
        }

        return report.ToString();
    }

    /// <summary>
    /// The host as the contract test serves it: OIDC off, every request made by Karim of payments-team, reading the shared
    /// Microcks, which holds the HTTP API contract itself as an imported API; the format checks of E1.10, which have no
    /// adapter yet, pass, so that a reviewed proposal is approved; GitHub holds the HTTP API contract in the one repository
    /// payments-team reaches.
    /// </summary>
    private sealed class ApiContractHost(string microcks) : FoundryHost
    {
        protected override string? Groups => "payments-team";

        /// <summary>The API of the seeded proposals: another test may have left it without owner in the shared Microcks.</summary>
        protected override IReadOnlyDictionary<string, string> Assigned => new Dictionary<string, string> { ["Order API"] = "payments-team" };

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks,
            ["foundry.microcks.timeout"] = "10s",
            ["foundry.github.team-bindings"] = "payments-team=payments/order-api",
            ["foundry.har.max-entries"] = "1",
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services
                .AddSingleton<IAsyncDeliveryChecks, Proposals.PassingFormatChecks>()
                .AddSingleton<IRepositoryContractsGateway, ApiContractOnGitHub>());
        }
    }

    /// <summary>GitHub as the contract test's host reads it: <c>payments/order-api</c> holds the HTTP API contract at <c>openapi.yaml</c> on
    /// <c>main</c>.</summary>
    private sealed class ApiContractOnGitHub : IRepositoryContractsGateway
    {
        public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractAt(location));

        private static readonly ContractLocation ApiContractLocation = ContractLocation.Of(Forge.GitHub, "payments/order-api", "main", "openapi.yaml");

        public static ContractDocument? ContractAt(ContractLocation location) =>
            location == ApiContractLocation ? new ContractDocument("openapi.yaml", File.ReadAllText(ApiContract("foundry-api.yaml"))) : null;
    }
}
