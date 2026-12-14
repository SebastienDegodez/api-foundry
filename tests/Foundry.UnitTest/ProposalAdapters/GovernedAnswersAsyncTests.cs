using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The anti-corruption layers of Contract governance hand the caller's token to the published query they ask: a caller
/// that cancelled stops the answer. What they answer is proven through the use cases that await them.
/// </summary>
public sealed class GovernedAnswersAsyncTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public async Task TheAdaptersHandTheCallersTokenToThePublishedQuery()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var token = cancelled.Token;
        var published = new StoppedPublishedQueries();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new GovernedCorrections(published).CorrectAsync(Payments, "git:order-api.yaml", token).AsTask());
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new GovernedUpdates(published).UpdateAsync(Payments, ApiIdentity.Of("Order API", "1.3"), token).AsTask());
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new GovernedCompatibility(published).ClassifyAsync("a", "b", token).AsTask());
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new GovernedContractLinks(published).ProposeAsync("openapi: 3.0.3\n", [], token).AsTask());
    }

    /// <summary>The published queries as a caller that cancelled finds them: each stops at its token.</summary>
    private sealed class StoppedPublishedQueries : IContractCorrections, IContractUpdates, IContractCompatibilities, IContractLinks
    {
        public ValueTask<ContractCorrectionViewModel> CorrectAsync(CorrectContractQuery query, CancellationToken cancellationToken) =>
            Stopped<ContractCorrectionViewModel>(cancellationToken);

        public ValueTask<ContractCorrectionViewModel> UpdateAsync(UpdateContractToTrafficQuery query, CancellationToken cancellationToken) =>
            Stopped<ContractCorrectionViewModel>(cancellationToken);

        public ContractCompatibilityViewModel Classify(string current, string proposed) => throw new InvalidOperationException("The adapters ask the async twin.");

        public ValueTask<ContractCompatibilityViewModel> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken) =>
            Stopped<ContractCompatibilityViewModel>(cancellationToken);

        public ValueTask<ContractLinksProposal> ProposeAsync(ProposeContractLinksQuery query, CancellationToken cancellationToken) =>
            Stopped<ContractLinksProposal>(cancellationToken);

        private static ValueTask<T> Stopped<T>(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new InvalidOperationException("The token was not handed on.");
        }
    }
}
