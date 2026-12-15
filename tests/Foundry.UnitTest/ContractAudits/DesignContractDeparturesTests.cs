using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// Contract governance reads the departures of a contract through Test design's published query: the adapter translates the
/// plain record into its own <see cref="ContractDepartures"/> and Test design's refusal into its own exception (E2.10, E2.13).
/// </summary>
public sealed class DesignContractDeparturesTests
{
    private static readonly TeamSpaceId Team = new("orders-team");
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");

    [Fact]
    public async Task The_departures_are_translated_from_the_published_record()
    {
        var published = new PublishedContractDepartures(
            "git",
            "order-api.yaml",
            "add-new",
            [new PublishedContractDepartures.DepartureView("POST /orders", "201", "body", "status", "value-outside-enum", ["\"SHIPPED\""])],
            new PublishedContractDepartures.Additions(
                [new PublishedContractDepartures.AdditionView("GET", "/orders/{id}", ["id"], "200")],
                [new PublishedContractDepartures.AdditionView("GET", "/items/{id}", ["id"], "404")]));

        var departures = await new DesignContractDepartures(new Published(published)).OfAsync(Team, OrderApi, TestContext.Current.CancellationToken);

        Assert.Equal(("git", "order-api.yaml"), (departures.Source, departures.Artifact));
        Assert.Equal(new ContractDepartures.Departure("POST /orders", "201", "body", "status", "value-outside-enum", ["\"SHIPPED\""]), Assert.Single(departures.Departures));
        Assert.Equal(new ContractDepartures.Addition("GET", "/orders/{id}", ["id"], "200"), Assert.Single(departures.Added));
        Assert.Equal(new ContractDepartures.Addition("GET", "/items/{id}", ["id"], "404"), Assert.Single(departures.AwaitingPattern));
    }

    [Fact]
    public async Task An_api_the_team_space_sees_no_divergence_of_is_contract_governance_s_own_refusal()
    {
        var refusal = await Assert.ThrowsAsync<ContractDeparturesNotFoundException>(
            async () => await new DesignContractDepartures(new Published(null, new DivergenceNotFoundException("Order API 1.3")))
                .OfAsync(Team, OrderApi, TestContext.Current.CancellationToken));

        Assert.Equal("Order API 1.3", refusal.Api);
        Assert.Equal(ContractDeparturesNotFoundException.Reason, refusal.Message);
        Assert.IsType<DivergenceNotFoundException>(refusal.InnerException);
    }

    private sealed class Published(PublishedContractDepartures? answer, Exception? refusal = null) : IDesignContractDepartures
    {
        public ValueTask<PublishedContractDepartures> RetrieveAsync(RetrieveContractDeparturesQuery query, CancellationToken cancellationToken) =>
            refusal is null ? ValueTask.FromResult(answer!) : ValueTask.FromException<PublishedContractDepartures>(refusal);
    }
}
