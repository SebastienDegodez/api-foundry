using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// A contract that cannot be audited is left out, logged with its key and why (never what the parser quoted of it), and
/// listed as unreadable; the others are audited.
/// </summary>
public sealed class LeftOutContractsTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly InMemorySources sources = new();

    [Fact]
    public async Task EachContractLeftOutIsLoggedWithItsKeyAndWhyAndTheOthersAreAudited()
    {
        var ownership = new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader());
        var declared = new TeamSpaceContracts(sources);
        var owned = new OwnedAuditSourceReader(
            sources,
            ownership,
            new TeamDeclaredRepositories(declared),
            new TeamPrimarySources(new TeamSpacePrimarySources(new ByDefault())));
        var auditContracts = new AuditContractsUseCase(
            new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources,
                    new TeamDeclaredContractFiles(declared), sources, sources, sources))),
            sources,
            new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)),
            new StoppedClock(),
            sources,
            owned,
            sources);
        sources.ImportApi(ApiIdentity.Of("Order API", "1.3"), "Order API-1.3.yaml", AuditedContracts.OrderApi, AuditedContracts.OrderApiOutline());
        sources.ImportTwice(ApiIdentity.Of("Twice API", "1.0"), "Twice\nAPI-1.0.yaml");
        sources.ImportBroken(ApiIdentity.Of("Broken API", "1.0"), "Broken API-1.0.yaml");
        sources.ImportBroken(ApiIdentity.Of("Nameless API", "1.0"), " ");

        var overview = await auditContracts.AuditAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(["microcks:Order API-1.3.yaml"], overview.Contracts.Select(summary => summary.Key));
        Assert.Equal(["microcks:Twice\nAPI-1.0.yaml", "microcks:Broken API-1.0.yaml", "microcks: "], overview.Unreadable);
        Assert.Equal(
            [
                "microcks:Twice\\u000aAPI-1.0.yaml: DUPLICATE_KEY",
                "microcks:Broken API-1.0.yaml: InvalidOperationException",
                "microcks: : ArgumentException",
            ],
            sources.Left);
    }

    private sealed class ByDefault : ITeamContractSourcesGateway
    {
        public ValueTask<global::Foundry.Domain.SharedKernel.PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(PrimarySource(teamSpaceId));

        public PrimarySource PrimarySource(TeamSpaceId teamSpaceId) => Foundry.Domain.SharedKernel.PrimarySource.Git;
    }
}
