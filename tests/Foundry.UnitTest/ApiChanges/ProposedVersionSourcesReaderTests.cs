using Foundry.Application.Design.Published;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.ApiChanges;

/// <summary>
/// The forge of a bound repository that does not answer is refused by the other context as
/// <see cref="RepositoryUnavailableException"/>; the adapter that reads it translates each read into the catalogue's own
/// <see cref="CatalogueRepositoryUnavailableException"/> (FR-301).
/// </summary>
public sealed class ProposedVersionSourcesReaderTests
{
    private static readonly RepositoryName Contracts = new(Forge.GitHub, "acme/payments-contracts");
    private static readonly OpenPullRequest Opened = new(42, new Uri("https://github.com/acme/payments-contracts/pull/42"), "a1b2c3d");

    private readonly ProposedVersionSources forge = new();

    [Fact]
    public async Task The_listing_of_the_open_pull_requests_of_a_forge_that_does_not_answer_is_the_catalogue_s_own_refusal()
    {
        forge.Unreachable(Contracts);

        var refusal = await Assert.ThrowsAsync<CatalogueRepositoryUnavailableException>(
            async () => await Reader().OpenOnAsync(Contracts, TestContext.Current.CancellationToken));

        Assert.IsType<RepositoryUnavailableException>(refusal.InnerException);
    }

    [Fact]
    public async Task The_contract_files_of_a_pull_request_of_a_forge_that_does_not_answer_are_the_catalogue_s_own_refusal()
    {
        forge.ContractsUnreadable(Contracts);

        var refusal = await Assert.ThrowsAsync<CatalogueRepositoryUnavailableException>(
            async () => await Reader().ContractsOfAsync(Contracts, Opened, TestContext.Current.CancellationToken));

        Assert.IsType<RepositoryUnavailableException>(refusal.InnerException);
    }

    [Fact]
    public async Task The_outcome_of_a_pull_request_of_a_forge_that_does_not_answer_is_the_catalogue_s_own_refusal()
    {
        forge.OutcomesUnreadable(Contracts);

        var refusal = await Assert.ThrowsAsync<CatalogueRepositoryUnavailableException>(
            async () => await Reader().OutcomeOfAsync(Contracts, 42, TestContext.Current.CancellationToken));

        Assert.IsType<RepositoryUnavailableException>(refusal.InnerException);
    }

    private ProposedVersionSourcesReader Reader() => new(forge, null!, null!, null!, null!, forge);
}
