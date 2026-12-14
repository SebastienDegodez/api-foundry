using Foundry.Application.ContractAudits;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The APIs without contract beyond the scenarios of catalogue-without-contract.feature (EP-001-S15, FR-107), through the
/// pass of the catalogue and its readings: several proposed contracts of one name, a name Microcks holds, the order of the
/// catalogue, and the page of a name the catalogue does not hold without contract. The proposed contracts are those the
/// published query of Proposal and decision would answer; Microcks and the store are the doubles of CatalogueSources.
/// </summary>
public sealed class CatalogueWithoutContractTests
{
    private static readonly DateTimeOffset Monday = new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);

    private readonly CatalogueSources sources = new();
    private readonly List<ProposedApiRecord> proposed = [];

    [Fact]
    public async Task The_most_recently_proposed_contract_of_a_name_gives_its_team_and_its_review()
    {
        proposed.Add(Proposal("loyalty-points", "loyalty-team", Monday, ProposalReviewState.Rejected, Monday.AddHours(2)));
        proposed.Add(Proposal("loyalty-points", "rewards-team", Monday.AddDays(1), ProposalReviewState.InReview, null));
        proposed.Add(Proposal("loyalty-points", "loyalty-team", Monday.AddHours(1), ProposalReviewState.Accepted, Monday.AddHours(3)));

        var card = Assert.Single((await Read()).Apis);

        Assert.Equal([new TeamSpaceId("rewards-team")], card.Owner.Teams);
        Assert.Equal(new CatalogueProposalViewModel(ProposalReviewState.InReview, Monday.AddDays(1)), card.Proposal);
    }

    [Fact]
    public async Task A_name_Microcks_holds_keeps_its_card_with_contract_whatever_its_proposed_contract()
    {
        sources.ImportApi(new ImportedApi(ApiIdentity.Of("loyalty-points", "2.0.0"), [], []) { ImportedAt = Monday });
        proposed.Add(Proposal("loyalty-points", "loyalty-team", Monday.AddDays(1), ProposalReviewState.InReview, null));

        var card = Assert.Single((await Read()).Apis);

        Assert.Equal(ApiIdentity.Of("loyalty-points", "2.0.0"), card.Api);
        Assert.Null(card.Proposal);
        Assert.Empty((await Read(ContractState.WithoutContract)).Apis);
        AssertEmpty((await ReadProposed("loyalty-points")));
    }

    [Fact]
    public async Task The_APIs_without_contract_take_their_place_by_name_among_the_others()
    {
        sources.ImportApi(new ImportedApi(ApiIdentity.Of("acme-orders", "1.0.0"), [], []) { ImportedAt = Monday });
        sources.ImportApi(new ImportedApi(ApiIdentity.Of("Payments", "1.0.0"), [], []) { ImportedAt = Monday });
        proposed.Add(Proposal("stock-sync", "logistics-team", Monday, ProposalReviewState.InReview, null));
        proposed.Add(Proposal("label-printer", "labelling-team", Monday, ProposalReviewState.InReview, null));

        Assert.Equal(["acme-orders", "label-printer", "Payments", "stock-sync"], (await Read()).Apis.Select(api => api.Api.Name.Value));
    }

    [Fact]
    public async Task The_page_of_a_name_the_catalogue_does_not_hold_is_empty()
    {
        proposed.Add(Proposal("stock-sync", "logistics-team", Monday, ProposalReviewState.InReview, null));

        AssertEmpty((await ReadProposed("label-printer")));
    }

    [Fact]
    public async Task Before_the_first_pass_the_page_of_a_proposed_contract_is_empty()
    {

        AssertEmpty((await new ReadProposedContractUseCase(sources).HandleAsync(new ReadProposedContractQuery(new ApiName("stock-sync")), TestContext.Current.CancellationToken)));
    }

    private static void AssertEmpty(ProposedApiContractViewModel page)
    {
        Assert.Null(page.Api);
        Assert.Null(page.Owner);
        Assert.Null(page.Proposal);
        Assert.Empty(page.Operations);
    }

    private async Task<CatalogueViewModel> Read(ContractState? state = null)
    {
        await Project();
        return (await new ReadCatalogueUseCase(sources, new StalenessThreshold(TimeSpan.FromDays(7)), new PassClock())
            .HandleAsync(new ReadCatalogueQuery(new CatalogueFilter(CatalogueScope.All, null), state), TestContext.Current.CancellationToken));
    }

    private async Task<ProposedApiContractViewModel> ReadProposed(string name)
    {
        await Project();
        return (await new ReadProposedContractUseCase(sources).HandleAsync(new ReadProposedContractQuery(new ApiName(name)), TestContext.Current.CancellationToken));
    }

    private async Task Project()
    {
        var shapes = new YamlContractShapes();
        await new ProjectCatalogueUseCase(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()),
            new RestApiIndicators(
                new ContractGovernanceAudits(new ImportedContractAudits(
                    new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                        new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                new ProposedVersionSourcesReader(
                    sources,
                    new ContractGovernanceVersions(new ContractIdentities(shapes)),
                    new TestDesignImportedContracts(new RetrieveImportedContractUseCase(sources)),
                    new ContractGovernanceCompatibility(new ContractCompatibilities(shapes))),
                sources),
            sources,
            new PassClock(),
            new ProposedApis(proposed)).HandleAsync(new ProjectCatalogueCommand(), TestContext.Current.CancellationToken);
    }

    private static ProposedApiRecord Proposal(string api, string team, DateTimeOffset proposedAt, ProposalReviewState state, DateTimeOffset? decidedAt) =>
        new(api, new TeamSpaceId(team), "0.1.0", proposedAt, state, decidedAt,
            [new ProposedOperationRecord("POST", "/" + api, [new ProposedFieldRecord("request", "id", true, ["string"])])]);

    private sealed class ProposedApis(IReadOnlyList<ProposedApiRecord> proposed) : IProposedApisGateway
    {
        public IReadOnlyList<ProposedApiRecord> Proposed() => proposed;

        public ValueTask<IReadOnlyList<ProposedApiRecord>> ProposedAsync(CancellationToken cancellationToken) => ValueTask.FromResult(Proposed());
    }
}
