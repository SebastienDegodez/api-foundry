using Foundry.Application.TeamSpace;
using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net;
using System.Text.Json;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What leaves Foundry once a proposal is reviewed (EP-014-S04): approval, archive and pull request. The host's format
/// checks and team folder have no adapter yet: here, doubles stand for them (every format check passes, payments-team's
/// folder names payments/order-api) and for the forge, which opens pull request 7; every other adapter is the host's
/// own.
/// </summary>
public sealed class ProposalDeliveryApiTest(ProposalDeliveryApiTest.DeliveryHost host) : IClassFixture<ProposalDeliveryApiTest.DeliveryHost>
{
    [Fact]
    public async Task An_approved_proposal_is_downloaded_as_an_archive_of_its_files()
    {
        var id = await Accepted();

        var (approval, proposal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/approval");
        using var client = host.CreateClient();
        using var archive = await client.SendAsync(Proposals.Request(HttpMethod.Get, $"/api/proposals/{id}/archive"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, approval);
        Assert.True(proposal.GetProperty("approved").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, archive.StatusCode);
        Assert.Equal("application/zip", archive.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith("attachment; filename=\"", archive.Content.Headers.ContentDisposition?.ToString(), StringComparison.Ordinal);
        using var zip = new ZipArchive(await archive.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));
        Assert.Equal([Proposals.ExamplesPath], zip.Entries.Select(entry => entry.FullName));
    }

    [Fact]
    public async Task An_item_of_an_approved_proposal_is_no_longer_decided()
    {
        var id = await Accepted();
        await Send(HttpMethod.Post, $"/api/proposals/{id}/approval");

        var (status, refusal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/reject", new { operation = Proposals.Operation, itemName = Proposals.Nominal });

        Assert.Equal((HttpStatusCode.Conflict, "ProposalAlreadyApproved"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task The_pull_request_is_opened_onto_the_base_branch_and_journaled()
    {
        var id = await Accepted();

        using var client = host.CreateClient();
        using var response = await client.SendAsync(Proposals.Request(HttpMethod.Post, $"/api/proposals/{id}/pull-request",
            json: new { repository = "payments/order-api", @base = "main" }), TestContext.Current.CancellationToken);
        var opened = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement;
        var (_, journal) = await Send(HttpMethod.Get, $"/api/decisions?proposal={id}");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(OpeningForge.Address, response.Headers.Location);
        Assert.Equal(OpeningForge.Address.ToString(), opened.GetProperty("address").GetString());
        Assert.StartsWith("foundry/", opened.GetProperty("branch").GetString(), StringComparison.Ordinal);
        Assert.Contains("pull_request_opened", journal.GetProperty("entries").EnumerateArray().Select(entry => entry.GetProperty("decision").GetString()));
        // The delivery that followed a decision links to the proposal's archive.
        var delivered = journal.GetProperty("entries").EnumerateArray().Where(entry => entry.GetProperty("delivery").ValueKind == JsonValueKind.Object).ToList();
        Assert.NotEmpty(delivered);
        Assert.All(delivered, entry => Assert.Equal($"/api/proposals/{id}/archive", entry.GetProperty("delivery").GetProperty("href").GetString()));
    }

    // #1207: each creation of a proposal is undone at the address it was asked at
    [Theory]
    [InlineData("/api/proposals")]
    [InlineData("/api/proposals/microcks")]
    [InlineData("/api/proposals/repository")]
    [InlineData("/api/proposals/scenarios")]
    [InlineData("/api/traffic/candidates")]
    [InlineData("/api/workflows/arazzo-examples")]
    public async Task A_proposal_is_taken_back_at_the_address_it_was_asked_at(string asked)
    {
        var id = await Accepted();

        var (discarded, _) = await Send(HttpMethod.Delete, $"{asked}/{id}");
        var (twice, _) = await Send(HttpMethod.Delete, $"{asked}/{id}");
        var (read, refusal) = await Send(HttpMethod.Get, $"/api/proposals/{id}");

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent), (discarded, twice));
        Assert.Equal((HttpStatusCode.NotFound, "ProposalNotFound"), (read, Proposals.Refusal(refusal)));
        var (_, journal) = await Send(HttpMethod.Get, $"/api/decisions?proposal={id}");
        var told = journal.GetProperty("entries").EnumerateArray().Where(entry => entry.GetProperty("decision").GetString() == "proposal_discarded").ToList();
        Assert.Equal(2, told.Count);
        Assert.All(told, entry => Assert.Equal("nadia", entry.GetProperty("reviewer").GetString()));
    }

    // Journaled without being removed, it would read as taken back while it is still reviewed.
    [Fact]
    public async Task A_proposal_is_taken_back_whole_even_when_the_caller_leaves_meanwhile()
    {
        var id = await Accepted();
        using CancellationTokenSource leaves = new();
        using var client = host.CreateClient();
        host.Clock.WhenRead = leaves.Cancel;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.SendAsync(Proposals.Request(HttpMethod.Delete, $"/api/proposals/{id}"), leaves.Token));

        for (var tries = 0; tries < 100 && (await Send(HttpMethod.Get, $"/api/proposals/{id}")).Status != HttpStatusCode.NotFound; tries++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"/api/proposals/{id}")).Status);
    }

    // #1207: this host is connected to no forge that closes; found by the identifier its opening gave, the pull request stays open.
    [Fact]
    public async Task The_pull_request_of_a_proposal_is_not_closed_while_its_forge_does_not_answer()
    {
        var id = await Accepted();
        var (_, opened) = await Send(HttpMethod.Post, $"/api/proposals/{id}/pull-request", new { repository = "payments/order-api", @base = "main" });

        var (status, refusal) = await Send(HttpMethod.Delete, $"/api/proposals/{id}/pull-request/{opened.GetProperty("id").GetString()}");

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "ForgeUnavailable"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_proposal_a_pull_request_was_opened_from_is_not_taken_back()
    {
        var id = await Accepted();
        await Send(HttpMethod.Post, $"/api/proposals/{id}/pull-request", new { repository = "payments/order-api", @base = "main" });

        var (status, refusal) = await Send(HttpMethod.Delete, $"/api/proposals/{id}");

        Assert.Equal((HttpStatusCode.Conflict, "ProposalDelivered"), (status, Proposals.Refusal(refusal)));
        Assert.Equal([OpeningForge.Address.ToString()], refusal.GetProperty("parameters").EnumerateArray().Select(one => one.GetString()));
        Assert.Contains(OpeningForge.Address.ToString(), refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    // E1.11 — the pull request of an events API carries its whole examples file as reviewed, at the path the base may already
    // hold: that file is replaced, not merged into, and the pull request shows the difference. No other file is touched.
    [Fact]
    public async Task The_pull_request_of_an_events_api_carries_its_whole_examples_file_as_reviewed()
    {
        const string Events = "asyncapi: 2.6.0\ninfo: {title: orders-events, version: 1.0.0}\nchannels:\n  orders/created:\n"
            + "    subscribe: {message: {name: OrderCreated, payload: {type: object, required: [amount], properties: {amount: {type: integer, minimum: 1, maximum: 1000}}}}}\n";
        const string Operation = "SUBSCRIBE orders/created";
        using var client = host.CreateClient();
        var (refused, refusal) = await Generated(client, "orders-events.yaml", Events, "state-transitions");
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "TechniqueNotForEvents"), (refused, refusal.GetProperty("reason").GetString()));
        using var form = new MultipartFormDataContent { { new StringContent(Events), "contract", "orders-events.yaml" } };
        using var generation = Proposals.Request(HttpMethod.Post, "/api/proposals");
        generation.Content = form;
        var (_, proposal) = await Proposals.SendAsync(client, generation);
        var route = "/api/proposals/" + proposal.GetProperty("proposalId").GetString();
        await Send(HttpMethod.Post, route + "/items/correct", new { operation = Operation, itemName = "OrderCreated nominal", path = "eventMessage.payload.amount", value = "250" });
        foreach (var name in proposal.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("itemName").GetString()))
        {
            await Send(HttpMethod.Post, route + "/items/accept", new { operation = Operation, itemName = name });
        }

        var (status, opened) = await Send(HttpMethod.Post, route + "/pull-request", new { repository = "payments/order-api", @base = "main" });

        Assert.Equal(HttpStatusCode.Created, status);
        var forge = Assert.IsType<OpeningForge>(host.Services.GetRequiredService<IPullRequestForgeGateway>());
        var delivery = Assert.Single(forge.Deliveries, delivery => delivery.Branch().Value == opened.GetProperty("branch").GetString());
        var file = Assert.Single(delivery.Files());
        Assert.Equal("examples/orders-events-1.0.0.examples.yaml", file.Path);
        Assert.Contains("    OrderCreated nominal:\n      eventMessage:\n        payload:\n          amount: 250\n", file.Content, StringComparison.Ordinal);
        Assert.Contains("    OrderCreated boundary.values amount 1000:\n", file.Content, StringComparison.Ordinal);
        Assert.Empty(delivery.Expected());
    }

    // E1.11 — the pull request of a GraphQL API carries its examples as reviewed; a technique for calls of REST is refused before.
    [Fact]
    public async Task The_pull_request_of_a_graphql_api_carries_its_examples_file_as_reviewed()
    {
        const string Operation = "QUERY rated";
        const string Films = "# microcksId: films-graph : 1.0.0\ntype Query { rated(stars: Int! = 3): Boolean! }";
        using var client = host.CreateClient();
        var (refused, refusal) = await Generated(client, "films-graph.graphql", Films, "state-transitions");
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "TechniqueNotForGraphQl"), (refused, refusal.GetProperty("reason").GetString()));

        var (_, proposal) = await Generated(client, "films-graph.graphql", Films, "nominal");
        Assert.Equal("GRAPHQL", proposal.GetProperty("protocol").GetString());
        var route = "/api/proposals/" + proposal.GetProperty("proposalId").GetString();
        await Send(HttpMethod.Post, route + "/items/correct", new { operation = Operation, itemName = "nominal", path = "request.body.variables.stars", value = "5" });
        await Send(HttpMethod.Post, route + "/items/accept", new { operation = Operation, itemName = "nominal" });

        var (status, opened) = await Send(HttpMethod.Post, route + "/pull-request", new { repository = "payments/order-api", @base = "main" });

        Assert.Equal(HttpStatusCode.Created, status);
        var forge = Assert.IsType<OpeningForge>(host.Services.GetRequiredService<IPullRequestForgeGateway>());
        var file = Assert.Single(Assert.Single(forge.Deliveries, delivery => delivery.Branch().Value == opened.GetProperty("branch").GetString()).Files());
        Assert.Equal("examples/films-graph-1.0.0.examples.yaml", file.Path);
        Assert.Contains("operations:\n  rated:\n    nominal:\n", file.Content, StringComparison.Ordinal);
        Assert.Contains("          variables:\n            stars: 5\n", file.Content, StringComparison.Ordinal);
    }

    // E1.11 — the pull request of a gRPC service carries its examples and its dispatchers as reviewed; a technique a .proto file writes nothing for is refused before.
    [Fact]
    public async Task The_pull_request_of_a_gRPC_service_carries_its_examples_and_its_dispatchers_as_reviewed()
    {
        const string Operation = "Create";
        const string Desk = "equivalence.partitions way DESK";
        const string Post = "equivalence.partitions way POST";
        const string Home = "equivalence.partitions way HOME";
        const string Refunds = "syntax = \"proto3\"; package acme.lab.v1; import \"google/protobuf/wrappers.proto\"; message Held { int32 rank = 1; Way way = 2; enum Way { DESK = 0; POST = 1; HOME = 2; } } service Refunds { rpc Create (Held) returns (Held); rpc Tell (Held) returns (google.protobuf.StringValue); }";
        using var client = host.CreateClient();
        var (refused, refusal) = await Generated(client, "refunds.proto", Refunds, "boundary-values");
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "TechniqueNotForGrpc"), (refused, refusal.GetProperty("reason").GetString()));

        var (_, proposal) = await Generated(client, "refunds.proto", Refunds, "equivalence-partitions");
        Assert.Equal("GRPC", proposal.GetProperty("protocol").GetString());
        var route = "/api/proposals/" + proposal.GetProperty("proposalId").GetString();
        await Send(HttpMethod.Post, route + "/items/correct", new { operation = Operation, itemName = Post, path = "request.body.rank", value = "5" });
        await Send(HttpMethod.Post, route + "/items/accept", new { operation = Operation, itemName = Post });
        await Send(HttpMethod.Post, route + "/items/accept", new { operation = Operation, itemName = Desk });
        await Send(HttpMethod.Post, route + "/items/reject", new { operation = Operation, itemName = Home, reason = "unlikely" });

        var (status, opened) = await Send(HttpMethod.Post, route + "/pull-request", new { repository = "payments/order-api", @base = "main" });

        Assert.Equal(HttpStatusCode.Created, status);
        var forge = Assert.IsType<OpeningForge>(host.Services.GetRequiredService<IPullRequestForgeGateway>());
        List<ProposedFile> files = [.. Assert.Single(forge.Deliveries, delivery => delivery.Branch().Value == opened.GetProperty("branch").GetString()).Files()];
        Assert.Equal(["examples/acme.lab.v1.refunds-v1.examples.yaml", "examples/acme.lab.v1.refunds-v1.metadata.yaml"], files.Select(file => file.Path));
        Assert.Contains("    " + Post + ":\n      request:\n        body:\n          rank: 5\n", files[0].Content, StringComparison.Ordinal);
        Assert.True(files[1].Content.Contains(Post, StringComparison.Ordinal) && files[1].Content.Contains(Desk, StringComparison.Ordinal), files[1].Content);
        Assert.DoesNotContain(Home, files[1].Content, StringComparison.Ordinal);
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Generated(HttpClient client, string file, string contract, string technique)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent(contract), "contract", file },
            { new StringContent(technique), "technique" },
        };
        using var generation = Proposals.Request(HttpMethod.Post, "/api/proposals");
        generation.Content = form;
        return await Proposals.SendAsync(client, generation);
    }

    [Fact]
    public async Task A_repository_the_team_does_not_reach_is_not_found()
    {
        var id = await Accepted();

        var (status, refusal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/pull-request", new { repository = "orders/order-api", @base = "main" });

        Assert.Equal((HttpStatusCode.NotFound, "ForgeRepositoryNotFound"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["orders/order-api", "main"], refusal.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()));
    }

    private async Task<string> Accepted()
    {
        var id = await Proposals.Seed(host.Services);
        await Send(HttpMethod.Post, $"/api/proposals/{id}/items/accept", new { operation = Proposals.Operation, itemName = Proposals.Nominal });
        await Send(HttpMethod.Post, $"/api/proposals/{id}/items/accept", new { operation = Proposals.Operation, itemName = Proposals.Declared });
        return id;
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, object? json = null)
    {
        using var client = host.CreateClient();
        return await Proposals.SendAsync(client, Proposals.Request(method, route, json: json));
    }

    /// <summary>The host, payments-team bound to payments/order-api, with the doubles of the adapters not built yet.</summary>
    public sealed class DeliveryHost : FoundryHost
    {
        internal WatchedClock Clock { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("foundry:github:team-bindings", "payments-team=payments/order-api");
            builder.ConfigureTestServices(services => services
                .AddSingleton<IAsyncDeliveryChecks, Proposals.PassingFormatChecks>()
                .AddSingleton<ITeamRepositoriesGateway, PaymentsRepositories>()
                .AddSingleton<IDecisionClock>(Clock)
                .AddSingleton<IPullRequestForgeGateway, OpeningForge>());
        }
    }

    /// <summary>The clock of the decisions, which tells once when it is read: a decision is about to be written.</summary>
    internal sealed class WatchedClock : IDecisionClock
    {
        public Action? WhenRead { get; set; }

        public DateTimeOffset Now()
        {
            var told = WhenRead;
            WhenRead = null;
            told?.Invoke();
            return DateTimeOffset.UtcNow;
        }
    }

    private sealed class PaymentsRepositories : ITeamRepositoriesGateway
    {
        public ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(
                teamSpaceId.Value == Proposals.TeamSpace ? new AllowedRepositories([new RepositoryName(Forge.GitHub, "payments/order-api")]) : AllowedRepositories.None());
    }

    private sealed class OpeningForge : IPullRequestForgeGateway
    {
        public static readonly Uri Address = new("https://github.com/payments/order-api/pull/7");

        public ValueTask<Uri?> AddressOfAsync(Foundry.Domain.SharedKernel.RepositoryName repository, Foundry.Domain.SharedKernel.BranchName head, CancellationToken cancellationToken) =>
            ValueTask.FromResult<Uri?>(null);

        /// <summary>The deliveries the pull requests were opened with.</summary>
        public ConcurrentQueue<PullRequestDelivery> Deliveries { get; } = [];

        public ValueTask<OpenedPullRequest> OpenAsync(PullRequestDelivery delivery, CancellationToken cancellationToken)
        {
            Deliveries.Enqueue(delivery);
            return ValueTask.FromResult(new OpenedPullRequest(Address, delivery.Branch(), new PullRequestPin("7", new MergeCommit("abc123"))));
        }
    }
}
