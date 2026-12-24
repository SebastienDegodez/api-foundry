using Foundry.Api.Security;
using Microsoft.AspNetCore.Http;
using Foundry.Domain.Access;
using System.Security.Claims;
using System.Net.Http.Json;
using System.Text.Json;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.DependencyInjection;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The proposals the proposal route tests review: Order API 1.3, one APIExamples file, two pending items (the nominal read
/// of an order, traced to the contract, and its declared 404), saved in the host's store as a generation would have
/// submitted it. The generation itself waits for the contract reader of EP-015.
/// </summary>
internal static class Proposals
{
    public const string TeamSpace = "payments-team";
    public const string Operation = "GET /orders/{id}";
    public const string Nominal = "nominal-1";
    public const string Declared = "declared-error-404";
    public const string ExamplesPath = "examples/order-api-1.3.examples.yaml";

    private const string Examples = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: Order API\n  version: '1.3'\noperations:\n"
        + "  GET /orders/{id}:\n    nominal-1:\n      request:\n        parameters:\n          id: 42\n      response:\n        status: 200\n"
        + "    declared-error-404:\n      request:\n        parameters:\n          id: 404\n      response:\n        status: 404\n";

    /// <summary>The contract Order API 1.3 is designed from, when a proposal is seeded with it: an order id is a whole number from 1.</summary>
    public const string Contract = "openapi: 3.0.3\ninfo: {title: Order API, version: '1.3'}\npaths:\n  /orders/{id}:\n    get:\n"
        + "      parameters:\n        - {name: id, in: path, required: true, schema: {type: integer, minimum: 1}}\n"
        + "      responses:\n        '200': {description: the order}\n        '404': {description: no such order}\n";

    /// <summary>A new proposal of payments-team in the host's store; its id.</summary>
    public static Task<string> Seed(IServiceProvider services, string teamSpace = TeamSpace) => Seed(services, Guid.NewGuid().ToString(), teamSpace);

    /// <summary>The same proposal under this id.</summary>
    public static Task<string> Seed(IServiceProvider services, string proposalId, string teamSpace) => Seed(services, proposalId, teamSpace, null);

    /// <summary>A new proposal of payments-team designed from <see cref="Contract"/>; its id.</summary>
    public static Task<string> SeedWithContract(IServiceProvider services) =>
        Seed(services, Guid.NewGuid().ToString(), TeamSpace, new SourceContract("order-api-1.3.yaml", Contract));

    /// <summary>A new proposal of payments-team whose nominal item holds one value from each of these origins, in their order; its id.</summary>
    public static Task<string> SeedWithOrigins(IServiceProvider services, IReadOnlyList<string> origins) =>
        Seed(services, Guid.NewGuid().ToString(), TeamSpace, null,
            [.. origins.Select((origin, rank) => new ValueProvenance("request.parameters.v" + rank, "value " + rank, origin))]);

    /// <summary>A new proposal of payments-team that could not vary the id of its operation, no constraint bounding it; its id.</summary>
    public static Task<string> SeedWithGap(IServiceProvider services) =>
        Seed(services, Guid.NewGuid().ToString(), TeamSpace, null, [new ValueProvenance("request.parameters.id", "42", "contract")],
            [new Foundry.Domain.Proposal.CoverageGap(new OperationKey(Operation), "id", new Provenance("boundary-values"), "no-constraint")]);

    private static Task<string> Seed(IServiceProvider services, string proposalId, string teamSpace, SourceContract? contract) =>
        Seed(services, proposalId, teamSpace, contract, [new ValueProvenance("request.parameters.id", "42", "contract")]);

    private static async Task<string> Seed(IServiceProvider services, string proposalId, string teamSpace, SourceContract? contract, ValueProvenance[] values,
        Foundry.Domain.Proposal.CoverageGap[]? gaps = null)
    {
        var id = new ProposalId(proposalId);
        var content = new ProposedContent(
            new ProposalSubject(ApiIdentity.Of("Order API", "1.3"), new FileStem("order-api-1.3")),
            new ProposedFiles([new ProposedFile(ExamplesPath, Examples)]),
            new CoverageReport([.. gaps ?? []]));
        var key = new OperationKey(Operation);
        await services.GetRequiredService<IProposalRepository>().SaveAsync(DomainProposal.Submit(id, new TeamSpaceId(teamSpace), new ProposedDelivery(content, contract),
            [
                ReviewItem.Pending(new ReviewItemKey(key, new ItemName(Nominal)),
                    new Provenance("nominal", null, new ItemValues([.. values], []))),
                ReviewItem.Pending(new ReviewItemKey(key, new ItemName(Declared)), new Provenance("declared-error")),
            ],
            [], []), TestContext.Current.CancellationToken);
        return id.Value;
    }

    public static HttpRequestMessage Request(HttpMethod method, string route, string groups = TeamSpace, object? json = null)
    {
        var request = new HttpRequestMessage(method, route);
        request.Headers.Add(TestIdentity.Header, groups);
        request.Headers.Add("Accept-Language", "en");
        if (json is not null)
        {
            request.Content = JsonContent.Create(json);
        }

        return request;
    }

    public static async Task<(System.Net.HttpStatusCode Status, JsonElement Body)> SendAsync(HttpClient client, HttpRequestMessage request)
    {
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        if (!response.IsSuccessStatusCode && text.Length > 0)
        {
            // A refusal is an RFC 9457 problem, whose status is the answer's.
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal((int)response.StatusCode, JsonDocument.Parse(text).RootElement.GetProperty("status").GetInt32());
        }

        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    public static string Refusal(JsonElement body) => body.GetProperty("reason").GetString()!;

    /// <summary>Both items of a seeded proposal accepted by Nadia, as the review routes would.</summary>
    public static async Task AcceptBoth(IServiceProvider services, string proposalId)
    {
        ActAsAMember(services);
        var accept = services.GetRequiredService<AcceptItemUseCase>();
        foreach (var item in new[] { Nominal, Declared })
        {
            await accept.HandleAsync(new AcceptItemCommand(new ProposalId(proposalId), new TeamSpaceId(TeamSpace),
                new ReviewItemKey(new OperationKey(Operation), new ItemName(item)), new Reviewer("nadia")), TestContext.Current.CancellationToken);
        }
    }

    /// <summary>The use cases called next, in the same asynchronous flow, act for a member of payments-team, as in a request they signed.</summary>
    public static void ActAsAMember(IServiceProvider services)
    {
        var request = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("groups", TeamSpace)], "test")) };
        request.Features.Set(RightsOfTheRequest.Read(InstanceRights.Undecided));
        services.GetRequiredService<IHttpContextAccessor>().HttpContext = request;
    }

    /// <summary>
    /// The format checks of E1.10, not built on the host yet (it fails them closed), passing every candidate: the domain's
    /// own checks on the files' text still run.
    /// </summary>
    public sealed class PassingFormatChecks : IAsyncDeliveryChecks
    {
        public CheckReport Check(DeliveryCandidate candidate) => candidate.Report(
            [.. new[] { DeliveryCheck.OpenapiValid, DeliveryCheck.ApiExamplesValid, DeliveryCheck.OperationKeysConform, DeliveryCheck.BodiesConform, DeliveryCheck.ArazzoValid }.Select(CheckResult.Passed)]);
    }
}
