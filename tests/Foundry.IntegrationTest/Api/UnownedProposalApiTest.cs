using System.Net;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// A proposal about an API that no team owns any more (A4.2): it is read, refused and closed, but nothing takes it to the contract of the API,
/// and each route that would says why (<c>ApiWithoutOwner</c>, 403).
/// </summary>
public sealed class UnownedProposalApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Item = """{"operation":"GET /orders/{id}","itemName":"nominal-1","reason":"no","path":"request.parameters.id","value":"43"}""";

    [Theory]
    [InlineData("POST", "items/accept", Item)]
    [InlineData("POST", "items/correct", Item)]
    [InlineData("POST", "approval", "{}")]
    [InlineData("POST", "pull-request", """{"forge":"github","repository":"acme/payments","base":"main"}""")]
    [InlineData("PUT", "pull-request-description", """{"title":"T","body":"B"}""")]
    public async Task What_takes_it_to_the_contract_is_refused(string method, string decision, string body) =>
        Assert.Equal((HttpStatusCode.Forbidden, "ApiWithoutOwner"), await DecideAsync(method, decision, body));

    [Fact]
    public async Task An_example_of_it_is_still_refused() =>
        Assert.Equal((HttpStatusCode.OK, null), await DecideAsync("POST", "items/reject", Item));

    private async Task<(HttpStatusCode Status, string? Reason)> DecideAsync(string method, string decision, string body)
    {
        var id = await Proposals.Seed(host.Services);
        await host.Services.GetRequiredService<ICatalogueStoreGateway>().WriteAsync(InternalCatalogue.Of(
            [new CatalogueEntry(new ServedApi(ApiIdentity.Of("Order API", "1.3"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportDate(null)))], DateTimeOffset.UtcNow), TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        using var request = Proposals.Request(new HttpMethod(method), $"/api/proposals/{id}/{decision}", json: JsonDocument.Parse(body).RootElement);

        var (status, answer) = await Proposals.SendAsync(client, request);
        return (status, answer.TryGetProperty("reason", out var reason) && status != HttpStatusCode.OK ? reason.GetString() : null);
    }
}
