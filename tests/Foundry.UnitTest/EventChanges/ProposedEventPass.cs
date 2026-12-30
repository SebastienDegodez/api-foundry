using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.GraphQlChanges;
using Foundry.UnitTest.GrpcChanges;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.EventChanges;

/// <summary>One pass of the projection over one imported API and one pull request that proposes a version of it.</summary>
internal static class ProposedEventPass
{
    internal static RepositoryName Repository { get; } = new(Forge.GitHub, "acme/orders-contracts");

    /// <summary>The pass of these sources, each contract read by these shapes and the contract of an Events API, or the schema of a GraphQL one, given by Microcks.</summary>
    internal static ProjectCatalogueUseCase Over(ProposedVersionSources sources, IContractShapes shapes, IDesignEventContracts events, TimeProvider clock, IDesignGraphQl? schemas = null, IDesignGrpc? services = null) => new(
        new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()))),
        new ProposedVersionSourcesReader(
            sources,
            new ContractGovernanceVersions(new ContractIdentities(shapes)),
            new ImportedContractsOfEveryKind(new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)), events, schemas ?? new HeldSchema(() => null), services ?? new HeldServices()),
            new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
            new ContractGovernanceAudits(new ImportedContractAudits(
                new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                    new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
            sources),
        sources,
        clock,
        NoProposedApis.Instance);

    internal static async Task<VersionComparisons> ComparedAsync(IContractShapes shapes, ImportedApi api, string inForce, string proposed)
    {
        var sources = new ProposedVersionSources();
        sources.Bind(new TeamBinding(new TeamSpaceId("orders-team"), new RepositoryScope(Forge.GitHub, Repository.Value)));
        if (api.Protocol is ImportedApiProtocol.Rest)
        {
            sources.Import(api, inForce);
        }
        else
        {
            sources.ImportWithoutContract(api);
        }

        sources.Open(Repository, 7, "a1b2c3d", "orders-events.yaml", proposed);
        await Over(sources, shapes, new HeldEvents(() => inForce), new PassTime()).HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        return (await sources.ReadAsync(TestContext.Current.CancellationToken))!.Comparisons;
    }
}

/// <summary>The AsyncAPI contract Microcks holds of the version in force; none, or no answer, as the test says.</summary>
internal sealed class HeldEvents(Func<string?> content) : IDesignEventContracts
{
    public ValueTask<PublishedImportedContractText?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult(content() is { } text ? new PublishedImportedContractText("orders-events.yaml", text) : null);
}
