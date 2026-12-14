using System.Net;
using System.Text.Json;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Forges;
using Foundry.IntegrationTest.ProposalPurge;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The delivered examples journal through the host (FR-104): Claire accepts an example of acme-payments 2.3.0 whose values
/// come from test traffic, the pull request opens through the real GitHub connector on the simulated GitHub of the shared
/// Microcks (#482), the hosted purge forgets the proposal after the team's retention of 7 days, and the team space still
/// shows the entry. The proposal store, the journals and the delivery checks are the host's own; the clock is stepped.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class DeliveredExamplesApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string TeamSpace = "payments-team";
    private const string Repository = "paiements/acme-payments";
    private const string Operation = "POST /refunds";
    private const string Example = "remboursement-partiel-25-eur";
    private const string ExamplesPath = "examples/acme-payments-2.3.0.examples.yaml";

    private const string Examples = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: acme-payments\n  version: '2.3.0'\n"
        + "operations:\n  POST /refunds:\n    remboursement-partiel-25-eur:\n      request:\n        body:\n          payment: pay_31Fz9c\n"
        + "          amount: 2500\n      response:\n        status: '201'\n        mediaType: application/json\n        body:\n"
        + "          payment: pay_31Fz9c\n          amount: 2500\n";

    private const string Contract = "openapi: 3.0.3\ninfo: {title: acme-payments, version: '2.3.0'}\npaths:\n  /refunds:\n    post:\n"
        + "      operationId: refunds.create\n      requestBody:\n        content:\n          application/json:\n            schema:\n"
        + "              type: object\n              properties:\n                payment: {type: string}\n                amount: {type: integer}\n"
        + "      responses:\n        '201':\n          description: the refund\n          content:\n            application/json:\n"
        + "              schema:\n                type: object\n                properties:\n                  payment: {type: string}\n"
        + "                  amount: {type: integer}\n";

    private static readonly DateTimeOffset Opened = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    // Walking skeleton of S1_Inès retrouve l'exemple relu par Claire après l'oubli de sa proposition
    [Fact]
    public async Task The_team_space_still_shows_the_example_Claire_reviewed_once_its_proposal_is_forgotten()
    {
        await using var host = new DeliveredExamplesHost(infrastructure);
        var id = await PullRequestOpened(host);

        host.Time.Advance(TimeSpan.FromDays(8));
        await Forgotten(host, id);
        var (status, journal) = await Send(host, HttpMethod.Get, "/api/delivered-examples");

        Assert.Equal(HttpStatusCode.OK, status);
        var entry = Assert.Single(journal.GetProperty("entries").EnumerateArray());
        Assert.Equal(["acme-payments", "2.3.0", Example, "Claire", "482"],
        [
            entry.GetProperty("api").GetString(), entry.GetProperty("version").GetString(), entry.GetProperty("example").GetString(),
            entry.GetProperty("reviewedBy").GetString(), entry.GetProperty("pullRequest").GetProperty("number").GetString(),
        ]);
    }

    [Fact]
    public async Task Neither_the_answer_nor_the_journal_file_holds_a_value_of_the_example()
    {
        await using var host = new DeliveredExamplesHost(infrastructure);
        await PullRequestOpened(host);

        using var client = host.CreateClient();
        using var response = await client.SendAsync(Proposals.Request(HttpMethod.Get, "/api/delivered-examples", TeamSpace), TestContext.Current.CancellationToken);
        var answer = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var file = await File.ReadAllTextAsync(Path.Combine(host.Decisions, TeamSpace, "delivered-examples.jsonl"), TestContext.Current.CancellationToken);

        Assert.Contains("\"origins\":[\"traffic\"]", answer, StringComparison.Ordinal);
        foreach (var text in new[] { answer, file })
        {
            Assert.DoesNotContain("2500", text, StringComparison.Ordinal);
            Assert.DoesNotContain("pay_31Fz9c", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Another_team_space_reads_none_of_these_entries()
    {
        await using var host = new DeliveredExamplesHost(infrastructure);
        await PullRequestOpened(host);

        var (status, journal) = await Send(host, HttpMethod.Get, "/api/delivered-examples", groups: "claims-team");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Empty(journal.GetProperty("entries").EnumerateArray());
    }

    /// <summary>The proposal saved as a generation submits it, its example accepted by Claire, its pull request opened.</summary>
    private static async Task<string> PullRequestOpened(DeliveredExamplesHost host)
    {
        var id = await Seed(host.Services);
        var (accepted, _) = await Send(host, HttpMethod.Post, $"/api/proposals/{id}/items/accept",
            new { operation = Operation, itemName = Example }, subject: "Claire");
        var (opened, refusal) = await Send(host, HttpMethod.Post, $"/api/proposals/{id}/pull-request", new { repository = Repository, @base = "main" });
        Assert.Equal(HttpStatusCode.OK, accepted);
        Assert.True(opened == HttpStatusCode.Created, "the pull request did not open: " + (int)opened + " " + refusal);
        return id;
    }

    /// <summary>Waits until the purge forgot the proposal: its review is no longer found.</summary>
    private static async Task Forgotten(DeliveredExamplesHost host, string id)
    {
        using var cancelling = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancelling.CancelAfter(Patience);
        while ((await Send(host, HttpMethod.Get, $"/api/proposals/{id}")).Status != HttpStatusCode.NotFound)
        {
            await Task.Delay(50, cancelling.Token);
        }
    }

    private static async Task<string> Seed(IServiceProvider services)
    {
        var id = new ProposalId(Guid.NewGuid().ToString());
        var content = new ProposedContent(
            new ProposalSubject(ApiIdentity.Of("acme-payments", "2.3.0"), new FileStem("acme-payments-2.3.0")),
            new ProposedFiles([new ProposedFile(ExamplesPath, Examples)]),
            new CoverageReport([]));
        await services.GetRequiredService<IProposalRepository>().SaveAsync(DomainProposal.Submit(id, new TeamSpaceId(TeamSpace),
            new ProposedDelivery(content, new SourceContract("acme-payments-2.3.0.yaml", Contract)),
            [
                ReviewItem.Pending(new ReviewItemKey(new OperationKey(Operation), new ItemName(Example)),
                    new Provenance("boundary-values", null, new ItemValues(
                        [new ValueProvenance("request.body.amount", "2500", "traffic"), new ValueProvenance("request.body.payment", "\"pay_31Fz9c\"", "traffic")], []))),
            ],
            [], []), TestContext.Current.CancellationToken);
        return id.Value;
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Send(DeliveredExamplesHost host, HttpMethod method, string route,
        object? json = null, string groups = TeamSpace, string? subject = null)
    {
        using var client = host.CreateClient();
        var request = Proposals.Request(method, route, groups, json);
        if (subject is not null)
        {
            request.Headers.Add(TestIdentity.SubjectHeader, subject);
        }

        return await Proposals.SendAsync(client, request);
    }

    /// <summary>
    /// The host on the simulated GitHub: the GitHub App the simulation knows, payments-team bound to paiements/acme-payments
    /// by the administrator and naming it in a copy of its team folder (retention 7 days), the purge every hour and the
    /// follow-up off, on a clock that starts when the pull request opens.
    /// </summary>
    private sealed class DeliveredExamplesHost(SharedInfrastructure infrastructure) : FoundryHost
    {
        private readonly string teamSpaces = TeamSpacesWithAcmePayments();

        public SteppedTime Time { get; } = new(Opened);

        public string Decisions { get; } = Path.Combine(Path.GetTempPath(), "foundry-delivered-" + Guid.NewGuid().ToString("N"));

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.github-app.id"] = GitHubSimulation.AppId,
            ["foundry.github-app.private-key-path"] = GitHubAppKeys.Pkcs1File(),
            ["foundry.github.url"] = GitHubSimulation.Simulation.Url(infrastructure).ToString(),
            ["foundry.github.team-bindings"] = TeamSpace + "=" + Repository,
            ["foundry.team-spaces.directory"] = teamSpaces,
            ["foundry.decisions.directory"] = Decisions,
            ["foundry.proposals.purge-interval"] = "PT1H",
            ["foundry.proposals.follow-up-interval"] = "PT0S",
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Time)));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                Directory.Delete(teamSpaces, recursive: true);
                if (Directory.Exists(Decisions))
                {
                    Directory.Delete(Decisions, recursive: true);
                }
            }
        }

        /// <summary>A copy of the test team folders where payments-team also names paiements/acme-payments; the shared ones stay as they are.</summary>
        private static string TeamSpacesWithAcmePayments()
        {
            var source = Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces");
            var copy = Directory.CreateTempSubdirectory("foundry-team-spaces-").FullName;
            foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(copy, Path.GetRelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target);
            }

            var configuration = Path.Combine(copy, TeamSpace, ".foundry", "config.yaml");
            File.WriteAllText(configuration, File.ReadAllText(configuration)
                .Replace("  github:\n", "  github:\n    - " + Repository + "\n", StringComparison.Ordinal));
            return copy;
        }
    }
}
