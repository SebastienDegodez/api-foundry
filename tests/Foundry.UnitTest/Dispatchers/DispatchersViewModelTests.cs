using Foundry.Application.Design;

namespace Foundry.UnitTest.Dispatchers;

/// <summary>
/// What the generation did with the dispatcher of one operation, as the report for a machine gives it per operation (#626
/// AC-06): only that operation's dispatcher written or kept, its unreached examples and its responses not generated.
/// </summary>
public sealed class DispatchersViewModelTests
{
    private const string Holders = "GET /holders/{holderId}";
    private const string Contracts = "GET /contracts/{contractId}";

    private static readonly DispatchersViewModel Dispatchers = new(
        [new WrittenDispatcherViewModel(Contracts, "FALLBACK", ["otherwise → \"declared-error-404\""]), new WrittenDispatcherViewModel(Holders, "JS", ["otherwise → \"nominal\""])],
        [new UnreachableExampleViewModel(Contracts, "a", "nominal"), new UnreachableExampleViewModel(Holders, "b", "nominal")],
        [new NotGeneratedErrorViewModel(Contracts, "429", "NotTiedToRequest"), new NotGeneratedErrorViewModel(Holders, "403", "CredentialValueUndefined")],
        [new FixedDispatcherViewModel(Contracts, "overrides.metadata.yaml"), new FixedDispatcherViewModel(Holders, "quotes.metadata.yaml")]);

    [Fact]
    public void One_operation_gets_only_its_own_dispatcher_examples_and_responses()
    {
        var holders = Dispatchers.For(Holders);

        Assert.Equal("JS", holders.Written?.Dispatcher);
        Assert.Equal(new FixedDispatcherViewModel(Holders, "quotes.metadata.yaml"), holders.Kept);
        Assert.Equal([new UnreachableExampleViewModel(Holders, "b", "nominal")], holders.Unreachable);
        Assert.Equal([new NotGeneratedErrorViewModel(Holders, "403", "CredentialValueUndefined")], holders.NotGenerated);
    }

    [Fact]
    public void An_operation_the_generation_did_nothing_for_gets_nothing()
    {
        var renewals = Dispatchers.For("POST /contracts/renewals");

        Assert.Null(renewals.Written);
        Assert.Null(renewals.Kept);
        Assert.Empty(renewals.Unreachable);
        Assert.Empty(renewals.NotGenerated);
    }
}
