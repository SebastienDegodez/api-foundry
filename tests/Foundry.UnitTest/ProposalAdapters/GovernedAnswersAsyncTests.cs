using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The async twins of the anti-corruption layers of Contract governance: they stop at once when the caller cancelled and
/// ask the published query, which is synchronous, nothing. What they answer is proven through the use cases that await them.
/// </summary>
public sealed class GovernedAnswersAsyncTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public async Task TheTwinsStopWhenTheCallerCancelled()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var token = cancelled.Token;

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new GovernedCorrections(null!).CorrectAsync(Payments, "git:order-api.yaml", token).AsTask());
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new GovernedUpdates(null!).UpdateAsync(Payments, ApiIdentity.Of("Order API", "1.3"), token).AsTask());
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new GovernedCompatibility(null!).ClassifyAsync("a", "b", token).AsTask());
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new GovernedContractLinks(null!).ProposeAsync("openapi: 3.0.3\n", [], token).AsTask());
    }
}
