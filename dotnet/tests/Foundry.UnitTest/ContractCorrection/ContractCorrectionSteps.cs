// Bindings of contract-correction.feature, from scripts/migration/steps2reqnroll.py on ContractCorrectionSteps.java: the
// scenarios audit the contracts of payments-team, then ask for the correction of one contract through
// CorrectContractUseCase, wired to the retrieval of the audit, Test design's retrieval of the team's contract and the
// editor, as a composition root wires them; every gateway is the in-memory InMemorySources. Only the steps of the
// scenarios that need the correction alone are bound: the others read the preview (diff, branch, checks, deliverable) or
// open the pull request (PreviewContractCorrection, OpenContractCorrectionPullRequest, not ported: EP-011-S13 #312), they
// wait in PendingScenarios and their steps are bound the day those handlers are ported.
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractAudits;
using Reqnroll;

namespace Foundry.UnitTest.ContractCorrection;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ContractCorrectionSteps
{
    private const string File = "openapi.yaml";

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly TeamSpaceId ClaimsTeam = new("claims-team");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "payments/order-api");
    private static readonly ContractLocation Location = ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", File);

    private readonly InMemorySources sources = new();
    private readonly AuditContractsUseCase auditContracts;
    private readonly CorrectContractUseCase correctContract;
    private IReadOnlyList<RepositoryName>? readBeforeKarim;
    private Exception? refusal;

    public ContractCorrectionSteps()
    {
        var ownership = new ApiOwnership(sources, new IdentifyRepositoryOwnerUseCase(sources));
        var declaredFiles = new RetrieveDeclaredContractFilesUseCase(sources);
        var declaration = new RepositoryDeclaration(sources);
        var owned = new OwnedAudits(sources, ownership, declaredFiles, new RetrievePrimarySourceUseCase(new GitIsPrimary()));
        var rulesets = new TeamRulesets(new RetrieveAuditRuleChoicesUseCase(new NoAuditRuleChoices()));
        auditContracts = new AuditContractsUseCase(
            new ListTeamContractsUseCase(ownership, sources, declaredFiles, declaration, sources, sources),
            sources,
            rulesets,
            new StoppedClock(),
            sources,
            owned,
            sources);
        correctContract = new CorrectContractUseCase(
            new RetrieveContractAuditUseCase(owned),
            new RetrieveTeamContractUseCase(ownership, sources, declaredFiles, declaration, sources),
            sources,
            new UnchangedEditor());
    }

    [Given(@"^Order API 1\.3 dans « openapi\.yaml » du dépôt payments/order-api de payments-team, avec son extension x-microcks-operation, ses quatre \$ref vers common\.yaml, la référence mal orthographiée et la création de commande sans réponse 4xx$")]
    public void TheReferenceContract()
    {
        InTheRepository(CorrectedContracts.WithBothDefects(), CorrectedContracts.Outline(0, CorrectedContracts.Adress, false));
    }

    [Given(@"l'audit des contrats de payments-team")]
    public void TheAuditOfPaymentsTeam()
    {
        auditContracts.Audit(PaymentsTeam);
    }

    [Given(@"« openapi.yaml » supprimé du dépôt depuis l'audit")]
    public void TheFileIsDeletedSinceTheAudit()
    {
        sources.Delete(Location);
    }

    [When(@"^Inès demande la correction de « (.*)»$")]
    public void InesAsksForTheCorrectionOf(string contract)
    {
        try
        {
            correctContract.Correct(new CorrectContractQuery(PaymentsTeam, contract.Trim()));
        }
        catch (Exception refused)
        {
            refusal = refused;
        }
    }

    [When(@"^Karim de claims-team demande la correction de « (.*)»$")]
    public void KarimAsksForTheCorrectionOf(string contract)
    {
        readBeforeKarim = sources.RepositoriesRead();
        refusal = Assert.ThrowsAny<Exception>(() => correctContract.Correct(new CorrectContractQuery(ClaimsTeam, contract.Trim())));
    }

    [Then(@"la correction est refusée : aucun audit de « git:openapi.yaml » pour claims-team")]
    public void TheCorrectionOfAnotherTeamIsRefused()
    {
        Assert.Equal("git:" + File, Assert.IsType<ContractAuditNotFoundException>(refusal).Contract);
    }

    [Then(@"^Karim n'a jamais lu le dépôt payments/order-api$")]
    public void KarimNeverReadTheRepository()
    {
        Assert.Equal(readBeforeKarim, sources.RepositoriesRead());
    }

    [Then(@"la correction est refusée : « git:openapi.yaml » n'est plus dans sa source")]
    public void TheCorrectionOfADeletedContractIsRefused()
    {
        Assert.Equal("git:" + File, Assert.IsType<ContractNoLongerFoundException>(refusal).Contract);
    }

    private void InTheRepository(string content, ContractOutline outline)
    {
        sources.SetUp(PaymentsTeam, new TeamSetup(new ContractSource(OrderRepository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Commit(Location, content, outline);
    }

    /// <summary>Every team holds its repository as the primary source.</summary>
    private sealed class GitIsPrimary : ITeamContractSourcesGateway
    {
        public PrimarySource PrimarySource(TeamSpaceId teamSpaceId) => Foundry.Domain.SharedKernel.PrimarySource.Git;
    }

    private sealed class NoAuditRuleChoices : ITeamAuditRulesGateway
    {
        public AuditRuleChoices? Read(TeamSpaceId teamSpaceId) => null;
    }

    /// <summary>The editor of the scenarios that stop before editing: the text comes back unchanged, no edit refused.</summary>
    private sealed class UnchangedEditor : IContractEditor
    {
        public EditedContract Edit(string content, IReadOnlyList<IContractEdit> edits) => new(content, []);
    }
}
