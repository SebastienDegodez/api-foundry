using System.Text;
using Foundry.Application.ContractAudits;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microcks.Testcontainers;
using Microcks.Testcontainers.Model;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The parity contract of the migration (EP-014, <c>scripts/migration/parity-contract.sh</c>): Microcks imports the OpenAPI
/// of the Java HTTP API (<c>docs/migration/foundry-api-java.yaml</c>) with the requests of
/// <c>docs/migration/parity/foundry-api-examples.yaml</c>, then tests the .NET host, started on a real port, with its
/// OpenAPI schema runner, on the operations ported so far (<c>docs/migration/parity/ported-operations.txt</c>).
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ParityContractTest(SharedInfrastructure infrastructure)
{
    private const string Service = "Foundry HTTP API (Java, frozen):java-frozen";
    private const string ParityOrder = """{"id":"42","status":"PAID"}""";

    /// <summary>The key of the Java contract audited in Microcks, as the examples of the audit routes name it.</summary>
    private const string AuditedContract = "microcks:Foundry HTTP API (Java, frozen)-java-frozen.yaml";

    /// <summary>The proposals the examples of the proposal routes review, one per route that changes it.</summary>
    private static readonly string[] SeededProposals =
        ["parity-review", "parity-accept", "parity-reject", "parity-approval", "parity-archive", "parity-description"];

    [Fact]
    public async Task Microcks_finds_the_dotnet_host_true_to_the_contract_of_the_Java_API_on_every_ported_operation()
    {
        var operations = PortedOperations();
        using var host = new ParityHost(infrastructure.Microcks.GetHttpEndpoint().ToString());
        host.UseKestrel(infrastructure.HostPort);
        host.StartServer();
        foreach (var proposal in SeededProposals)
        {
            Proposals.Seed(host.Services, proposal, Proposals.TeamSpace);
        }

        Proposals.AcceptBoth(host.Services, "parity-approval");
        Proposals.AcceptBoth(host.Services, "parity-archive");
        host.Services.GetRequiredService<ApproveProposalUseCase>().Handle(new ApproveProposalCommand(new ProposalId("parity-archive"), new TeamSpaceId(Proposals.TeamSpace)));

        // The traffic the examples of the traffic routes read: one flow without contract.
        host.Export(Proposals.TeamSpace, "parity-orders", TrafficCall.Get("/orders/42", ParityOrder), TrafficCall.Get("/orders/43", ParityOrder));

        infrastructure.Microcks.ImportAsMainArtifact(Migration("foundry-api-java.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(Migration("parity", "foundry-api-examples.yaml"));
        // EP-014-S05: payments-team's audit of the Java contract, read in Microcks, so that its findings, SARIF report and
        // correction preview answer 200 on the key the examples name.
        var audited = host.Services.GetRequiredService<AuditContractsUseCase>().Audit(new TeamSpaceId(Proposals.TeamSpace));
        Assert.Contains(AuditedContract, audited.Contracts.Select(contract => contract.Key));

        var result = await infrastructure.Microcks.TestEndpointAsync(new TestRequest
        {
            ServiceId = Service,
            RunnerType = TestRunnerType.OPEN_API_SCHEMA,
            TestEndpoint = $"http://host.testcontainers.internal:{infrastructure.HostPort}",
            FilteredOperations = operations,
            Timeout = TimeSpan.FromSeconds(30),
        }, TestContext.Current.CancellationToken);

        Assert.True(result.Success, Report(result));
        Assert.Equal(operations.Order(StringComparer.Ordinal), result.TestCaseResults.Select(test => test.OperationName).Order(StringComparer.Ordinal));
    }

    /// <summary>The ported operations, one per line, comments and blank lines left out.</summary>
    internal static List<string> PortedOperations() =>
        [.. File.ReadAllLines(Migration("parity", "ported-operations.txt"))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))];

    private static string Migration(params string[] path) => Path.Combine([AppContext.BaseDirectory, "Migration", .. path]);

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
    /// The host as the parity test serves it: OIDC off, every request made by Karim of payments-team, reading the shared
    /// Microcks, which holds the Java contract itself as an imported API; the format checks of E1.10, not ported yet, pass,
    /// so that a reviewed proposal is approved; GitHub holds the Java contract in the one repository payments-team reaches.
    /// </summary>
    private sealed class ParityHost(string microcks) : FoundryHost
    {
        protected override string? Groups => "payments-team";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks,
            ["foundry.microcks.timeout"] = "10s",
            ["foundry.github.team-bindings"] = "payments-team=payments/order-api",
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services
                .AddSingleton<IDeliveryChecks, Proposals.PassingFormatChecks>()
                .AddSingleton<IRepositoryContractsGateway, JavaContractOnGitHub>());
        }
    }

    /// <summary>GitHub as the parity host reads it: <c>payments/order-api</c> holds the Java contract at <c>openapi.yaml</c> on <c>main</c>.</summary>
    private sealed class JavaContractOnGitHub : IRepositoryContractsGateway
    {
        private static readonly ContractLocation JavaContract = ContractLocation.Of(Forge.GitHub, "payments/order-api", "main", "openapi.yaml");

        public ContractDocument? ContractAt(ContractLocation location) =>
            location == JavaContract ? new ContractDocument("openapi.yaml", File.ReadAllText(Migration("foundry-api-java.yaml"))) : null;
    }
}
