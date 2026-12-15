using Foundry.Application.TeamSpace;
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
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("foundry:github:team-bindings", "payments-team=payments/order-api");
            builder.ConfigureTestServices(services => services
                .AddSingleton<IAsyncDeliveryChecks, Proposals.PassingFormatChecks>()
                .AddSingleton<ITeamRepositoriesGateway, PaymentsRepositories>()
                .AddSingleton<IPullRequestForgeGateway, OpeningForge>());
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

        public ValueTask<OpenedPullRequest> OpenAsync(PullRequestDelivery delivery, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new OpenedPullRequest(Address, delivery.Branch(), null));

    }
}
