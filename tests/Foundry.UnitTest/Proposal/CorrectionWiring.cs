using Foundry.Infrastructure.Proposals;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamContext;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// The use cases of a contract correction wired on the in-memory CorrectionSources of payments-team, as the steps of
/// contract-correction.feature wire them, once the team's contracts have been audited.
/// </summary>
internal sealed class CorrectionWiring
{
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private readonly CorrectionSources sources;
    private readonly ContractCorrectionAnswers correct;

    private CorrectionWiring(CorrectionSources sources, ContractCorrectionAnswers correct)
    {
        this.sources = sources;
        this.correct = correct;
    }

    /// <summary>The wiring once the team's contracts have been audited.</summary>
    public static async Task<CorrectionWiring> AuditedAsync(CorrectionSources sources)
    {
        var ownership = new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader());
        var declaredFiles = new TeamSpaceContracts(sources);
        var owned = new OwnedAuditSourceReader(
            sources,
            ownership,
            new TeamDeclaredRepositories(declaredFiles),
            new TeamPrimarySources(new TeamSpacePrimarySources(new GitIsPrimary())));
        await new AuditContractsUseCase(
            new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources,
                    new TeamDeclaredContractFiles(declaredFiles), sources, sources, sources))),
            sources,
            new TeamAuditRuleChoices(new TeamSpaceAuditRules(new NoAuditRuleChoices())),
            new StoppedClock(),
            sources,
            owned,
            sources).AuditAsync(PaymentsTeam, TestContext.Current.CancellationToken);
        var correct = new ContractCorrectionAnswers(
            owned,
            new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)),
            new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources,
                    new TeamDeclaredContractFiles(declaredFiles), sources, sources, sources))),
            sources,
            sources);
        return new CorrectionWiring(sources, correct);
    }

    public ValueTask<ContractCorrectionPreviewViewModel> Preview(string contract) =>
        new PreviewContractCorrectionUseCase(
            new GovernedCorrections(correct),
            new GovernedCompatibility(new ContractCompatibilities(sources)),
            AdminBindings.DeclaredAndBound(sources),
            new EnglishLanguages(),
            new PlainWording(),
            new ScriptedDeliveryChecks()).PreviewAsync(new PreviewContractCorrectionQuery(PaymentsTeam, contract, new Reviewer("ines")), TestContext.Current.CancellationToken);

    public OpenContractCorrectionPullRequestUseCase OpenPullRequest(IContractChangeJournal journal, IPullRequestForgeGateway? forge = null) =>
        new(
            new GovernedCorrections(correct),
            new GovernedCompatibility(new ContractCompatibilities(sources)),
            AdminBindings.DeclaredAndBound(sources),
            new EnglishLanguages(),
            new PlainWording(),
            forge ?? sources,
            new ScriptedDeliveryChecks(),
            journal);

    private sealed class GitIsPrimary : ITeamContractSourcesGateway
    {
        public ValueTask<global::Foundry.Domain.SharedKernel.PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(PrimarySource(teamSpaceId));

        public PrimarySource PrimarySource(TeamSpaceId teamSpaceId) => Foundry.Domain.SharedKernel.PrimarySource.Git;
    }

    private sealed class NoAuditRuleChoices : ITeamAuditRulesGateway
    {
        public ValueTask<AuditRuleChoices?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Read(teamSpaceId));

        public AuditRuleChoices? Read(TeamSpaceId teamSpaceId) => null;
    }

    private sealed class EnglishLanguages : IPullRequestLanguagesGateway
    {
        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Language.English);
    }

    private sealed class PlainWording : IContractCorrectionWording
    {
        public string Title(Language language, string path) => "foundry: correct " + path;

        public string Body(Language language, string author, ContractCorrectionDraft correction, ProposedCompatibility compatibility) =>
            correction.Corrected() + " findings corrected for " + author;
    }
}
