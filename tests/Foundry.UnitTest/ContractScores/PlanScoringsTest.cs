using Foundry.Application.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractScores;

/// <summary>What the planning of the scorings says of an API it cannot plan.</summary>
public sealed class PlanScoringsTest
{
    [Fact]
    public async Task Each_API_that_cannot_be_planned_is_named_and_the_others_are_tried()
    {
        var planning = new PlanScoringsUseCase(new Unreadable(), null!, null!, TimeProvider.System);

        var failed = await Assert.ThrowsAsync<AggregateException>(() => planning.HandleAsync(new PlanScoringsCommand(PassId.New()), TestContext.Current.CancellationToken));

        Assert.Collection(failed.InnerExceptions.Cast<ContractNotScoredException>(),
            one => Assert.Contains("claims-api", one.Message, StringComparison.Ordinal),
            other => Assert.Contains("films-api", other.Message, StringComparison.Ordinal));
    }

    private sealed class Unreadable : IScorableContracts
    {
        public Task<IReadOnlyList<ApiIdentity>> ApisAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ApiIdentity>>([ApiIdentity.Of("claims-api", "1.0.0"), ApiIdentity.Of("films-api", "1.0.0")]);

        public Task<ScorableContract?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => throw new IOException("unreadable");
    }
}
