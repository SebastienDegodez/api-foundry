using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.GitHub;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.Toolkit.FoundryInstances;
using Foundry.Toolkit.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Composition of the catalogue (FR-101, FR-102): the store of its internal view and the lock that lets one replica
/// project at a time where <see cref="StateStorageModule"/> keeps them, the projection and the reading of the catalogue, with the staleness
/// threshold of the instance (NFR-03): <c>foundry.catalogue.stale-after</c> (<c>FOUNDRY_CATALOGUE_STALE_AFTER</c>), an
/// ISO-8601 duration (<c>P7D</c>, the default) or a number and a unit (<c>7d</c>, <c>12h</c>), read when the threshold is
/// first resolved, which the composition root does at the start: one that cannot be read, zero or negative stops the start
/// naming it. A threshold registered before is kept and the setting left unread. The pass audits the contract of each API
/// whose contract changed (EP-001-S03) with the contract audits of Contract governance (<c>AddContractAuditsModule</c>:
/// the outlines and the rulesets of the teams), the text of the contract read from Microcks.
/// </summary>
public static class CatalogueModule
{
    /// <summary>How long the command line waits for the answer of a mock or of a recette, as it waits for the instance.</summary>
    private static readonly TimeSpan TargetPatience = TimeSpan.FromSeconds(30);

    /// <summary>How long the list of the command line waits for the statuses of the contracts, which only complete it.</summary>
    private static readonly TimeSpan ScoresPatience = TimeSpan.FromSeconds(5);

    public const string StaleAfter = "foundry.catalogue.stale-after";

    /// <summary>The setting of the interval between two passes of the projection (<c>PT10M</c> unless set; zero or less switches it off).</summary>
    public const string ProjectionInterval = "foundry.catalogue.projection-interval";

    /// <summary>
    /// The setting of the interval between two passes of the projection of the views of the partner companies (<c>PT1M</c>
    /// unless set; at most <c>PT5M</c>, so that a decision reaches the « Portail partenaires » within five minutes, Q4; zero or
    /// less switches it off).
    /// </summary>
    public const string PartnerProjectionInterval = "foundry.catalogue.partner-projection-interval";

    /// <summary>The longest interval between two passes of the views of the partner companies (Q4).</summary>
    internal static readonly TimeSpan PartnerDelay = TimeSpan.FromMinutes(5);

    /// <summary>The interval of <see cref="PartnerProjectionInterval"/>, one minute unless set; one longer than five minutes stops the start, naming it.</summary>
    public static TimeSpan PartnerProjectionIntervalOf(IConfiguration configuration)
    {
        var interval = FoundryDurations.Parse(FoundrySettings.Text(configuration, PartnerProjectionInterval) is { Length: > 0 } text ? text : "PT1M");
        return interval <= PartnerDelay
            ? interval
            : throw new ArgumentException($"{PartnerProjectionInterval} is {interval}, longer than {PartnerDelay}: a partner would wait longer than five minutes", nameof(configuration));
    }

    /// <summary>
    /// The one writing of all a person outside the company reads (FR-601, FR-602, Q4), run by the host at its interval and by
    /// the entry point after a mask: the view of each partner company, then the « public » view, which a partner reads by
    /// signing out, each whatever became of the other. Reads what the last pass of the catalogue kept and the journals, never
    /// Microcks; it takes no projection lock, two replicas writing the same views from the same documents.
    /// </summary>
    public static Func<PassId, CancellationToken, Task> PartnerProjectionPassOf(IServiceProvider provider)
    {
        var project = provider.GetRequiredService<ProjectPartnerCataloguesUseCase>();
        var publish = provider.GetRequiredService<ProjectPublicCatalogueUseCase>();
        return StepsOf(
            async (pass, stopping) => await project.HandleAsync(new ProjectPartnerCataloguesCommand(pass), stopping),
            async (pass, stopping) => await publish.HandleAsync(new ProjectPublicCatalogueCommand(pass), stopping));
    }

    /// <summary>
    /// What the host runs at its interval: the writing above, then the mocks of the partners (FR-604), which the entry point never
    /// waits for: written from what the views are, then the sandbox repository brought to them, whatever became of the steps
    /// before, by one replica at a time (<see cref="PartnerMockPasses"/>). Without a declared repository, neither of the two reads anything else.
    /// </summary>
    public static Func<PassId, CancellationToken, Task> PartnerPassOf(IServiceProvider provider)
    {
        var project = provider.GetRequiredService<ProjectPartnerMocksUseCase>();
        var publish = provider.GetRequiredService<PublishPartnerMocksUseCase>();
        var passes = provider.GetRequiredService<PartnerMockPasses>();
        var mocks = StepsOf(
            async (pass, stopping) => await project.HandleAsync(new ProjectPartnerMocksCommand(pass), stopping),
            async (pass, stopping) => await publish.HandleAsync(new PublishPartnerMocksCommand(pass), stopping));
        return StepsOf(PartnerProjectionPassOf(provider), (pass, stopping) => passes.AloneAsync(token => mocks(pass, token), stopping));
    }

    /// <summary>The interval of <see cref="ProjectionInterval"/>, ten minutes unless set: the host refuses at start one it cannot run.</summary>
    internal static TimeSpan ProjectionIntervalOf(IConfiguration configuration) =>
        FoundryDurations.Parse(FoundrySettings.Text(configuration, ProjectionInterval) is { Length: > 0 } text ? text : "PT10M");

    internal static readonly TimeSpan StandardStaleAfter = TimeSpan.FromDays(7);

    private static readonly string[] MockSettings = ["foundry.microcks.console-url", "foundry.microcks.url"];

    /// <summary>
    /// The call of an operation from the command line (FR-501, FR-502): the operation read in the catalogue of this instance
    /// with the person's identity, the request sent to the mock of the API, which receives no identity.
    /// </summary>
    public static CallOperationUseCase Calling(FoundryInstance foundry) =>
        new(new PortalCallableOperations(foundry), new JsonCallBodies(), new MicrocksMocks(TargetPatience));

    /// <summary>What an operation of the catalogue of this instance takes and gives, described by the command line (P5.3): nothing is sent to its mock.</summary>
    public static DescribeOperationUseCase DescribingOperation(FoundryInstance foundry) => new(new PortalOperationDescriptions(foundry));

    /// <summary>What every operation of an API of the catalogue of this instance takes and gives, for the sheets of an agent (P5.4): nothing is sent to its mock.</summary>
    public static DescribeApiUseCase DescribingApi(FoundryInstance foundry) => new(new PortalOperationSignatures(foundry), new PortalOperationDescriptions(foundry));

    /// <summary>The sheet of a group of operations for an agent (P5.4), in the words of the page of an operation.</summary>
    public static WriteAgentSheetUseCase WritingAgentSheet() => new(new MessagesOperationContextWording());

    /// <summary>
    /// The call of an operation of the recette of an API from the command line (FR-502, NFR-04): the operation and the address its
    /// owner team declared read in the catalogue of this instance with the identity of the person, the request sent to that address
    /// with their secret, which the instance never receives.
    /// </summary>
    public static CallRecetteOperationUseCase CallingRecette(FoundryInstance foundry) =>
        new(new PortalCallableOperations(foundry), new PortalDeclaredRecettes(foundry), new PortalDiscoverableApis(foundry), new JsonCallBodies(), new HttpRecettes(TargetPatience));

    /// <summary>The APIs of the catalogue of this instance a person may see, listed by the command line (FR-501).</summary>
    public static DiscoverApisUseCase Discovering(FoundryInstance foundry) => new(new PortalDiscoverableApis(foundry), new PortalDiscoverableScores(foundry, ScoresPatience));

    /// <summary>The operations of an API of the catalogue of this instance, listed by the command line with their arguments (FR-501).</summary>
    public static ListCallableOperationsUseCase ListingOperations(FoundryInstance foundry) => new(new PortalOperationSignatures(foundry));

    public static IServiceCollection AddCatalogueModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        // The internal view, the operations of each API and the projection lock, in files or in SQLite (foundry.storage.mode).
        services.AddStateStorageModule(configuration);
        services.TryAddSingleton(_ => StalenessThresholdOf(configuration));
        // EP-001-S03: the dated summary of the audit of each contract that changed.
        services.TryAddSingleton<IImportedContractTexts, DesignImportedContractTexts>();
        // The passes read what Microcks holds of every API, those deleted from the catalogue included (A2.9): one restored is up to date at once.
        services.TryAddSingleton<IImportedContractAudits>(provider => new ImportedContractAudits(new DesignImportedContractTexts(WholeTextsOf(provider)),
            provider.GetRequiredService<IContractOutlines>(), provider.GetRequiredService<IAuditRuleChoices>()));
        services.TryAddSingleton<ICatalogueAudits, ContractGovernanceAudits>();
        // EP-003-S02: the versions the pull requests of the bound repositories propose, compared with the version in force.
        services.AddForgesModule(configuration);
        services.TryAddSingleton<RetrieveImportedContractUseCase>();
        services.TryAddSingleton<IContractIdentities, ContractIdentities>();
        services.TryAddSingleton<IContractVersions, ContractGovernanceVersions>();
        services.TryAddSingleton<IImportedContracts>(provider => new ImportedContractsOfEveryKind(
            new TestDesignImportedContracts(WholeTextsOf(provider)), provider.GetRequiredService<IDesignEventContracts>(), provider.GetRequiredService<IDesignGraphQl>(), provider.GetRequiredService<IDesignGrpc>()));
        services.TryAddSingleton<IContractCompatibilities, ContractCompatibilities>();
        services.TryAddSingleton<IContractCompatibility, ContractGovernanceCompatibility>();
        services.TryAddSingleton<IProposedVersionSources, ProposedVersionSourcesReader>();
        // EP-001-S10: the contract / traffic divergences of each API, counted by Test design from the counts of every
        // replica and the divergence decisions of each team space, as AddDesignModule keeps them.
        services.TryAddSingleton<IDesignApiDivergenceCounts, DivergenceCountsToldWhole>();
        services.TryAddSingleton<ITrafficDivergencesGateway, TestDesignTrafficDivergences>();
        // EP-001-S15: the APIs without contract, through the contracts Proposal and decision proposed from traffic.
        services.TryAddSingleton<IProposedApisGateway, ProposedApisOfTeamSpaces>();
        services.TryAddContractOwners();
        services.TryAddSingleton<IOwnedApis>(provider => provider.GetRequiredService<IContractOwners>());
        services.TryAddSingleton<IDesignContractOwners, OwnedApisOfDesign>();
        services.TryAddSingleton<IDesignOwnedApis>(provider => provider.GetRequiredService<IDesignContractOwners>());
        services.TryAddSingleton<IServedApiOwnerships>(provider => new DesignServedApiOwnerships(WholeOwnedOf(provider)));
        services.TryAddSingleton<ProjectCatalogueUseCase>();
        // One store, one instance and one gate per process: the read ports are the same instance as the gateways.
        // A5.2: the portal reads the kept catalogue with the private APIs of the journal of the visibility; each use case hides them.
        // A2.9: without the APIs deleted, whatever reads it. The passes and the administration of the deletions alone read the whole of it.
        services.TryAddSingleton<IKeptCatalogueGateway>(provider => new CatalogueWithoutDeleted(WholeCatalogueOf(provider), provider.GetRequiredService<IDeletedApis>()));
        services.TryAddSingleton<IDeletableApisGateway>(provider => new DeletableApisOfCatalogue(
            WholeCatalogueOf(provider), provider.GetRequiredService<IKeptPartnerDecisionsGateway>(), provider.GetRequiredService<IPartnerCompaniesGateway>()));
        services.TryAddSingleton<DeleteApiUseCase>();
        services.TryAddSingleton<RestoreApiUseCase>();
        services.TryAddSingleton<ListDeletedApisUseCase>();
        services.TryAddSingleton<IKeptApiOperationsGateway>(provider => provider.GetRequiredService<IApiOperationsStoreGateway>());
        // A5.2: whether a person of some teams sees an API, published for the other contexts (the SDK repositories, EP-007).
        services.TryAddSingleton<ISeenApis>(provider => new SeenApisWithoutDeleted(new SeenApis(provider.GetRequiredService<IKeptCatalogueGateway>()), provider.GetRequiredService<IDeletedApis>()));
        // EP-007: the version in force of an API and its published guides, for the SDK repositories, which follow it.
        services.TryAddSingleton<IContractsInForce>(provider => new ContractsInForce(
            provider.GetRequiredService<IKeptCatalogueGateway>(), provider.GetRequiredService<IKeptMigrationGuideReviewsGateway>(), MocksOf(configuration)));
        // The APIs an administrator assigns to a team space, and the partners they are open to (Team context, A4.1).
        services.TryAddSingleton<IAssignableApis>(provider => new AssignableApisWithoutDeleted(new CatalogueAssignableApis(provider.GetRequiredService<IKeptCatalogueGateway>(),
            provider.GetRequiredService<IKeptPartnerDecisionsGateway>(), provider.GetRequiredService<IPartnerCompaniesGateway>()), provider.GetRequiredService<IDeletedApis>()));
        services.TryAddSingleton<IReadersOnceOwned>(provider => new CatalogueReadersOnceOwned(provider.GetRequiredService<IKeptPartnerDecisionsGateway>(),
            provider.GetRequiredService<IPartnerCompaniesGateway>(), provider.GetRequiredService<IKeptVisibilitiesGateway>()));
        services.TryAddSingleton<IApiProvenances>(provider => new CatalogueApiProvenances(provider.GetRequiredService<IKeptCatalogueGateway>()));
        services.TryAddSingleton<IPartnerAccess>(provider => new CataloguePartnerAccess(provider.GetRequiredService<IKeptCatalogueGateway>(),
            provider.GetRequiredService<IKeptPartnerDecisionsGateway>(), provider.GetRequiredService<IPartnerCompaniesGateway>()));
        services.TryAddSingleton<IApisToTransfer>(provider => new CatalogueApisToTransfer(
            provider.GetRequiredService<IKeptCatalogueGateway>(), provider.GetRequiredService<IDeletedApis>(), provider.GetRequiredService<ITeamSpaceRepositoryOwners>()));
        // The APIs of a team space, among which a right on a single API is given (Access, A2.2).
        services.TryAddSingleton<ITeamSpaceApis>(provider => new TeamSpaceApisWithoutDeleted(new TeamSpaceApis(provider.GetRequiredService<IKeptCatalogueGateway>()), provider.GetRequiredService<IDeletedApis>()));
        services.TryAddSingleton(provider => new CatalogueFreshness(provider.GetRequiredService<StalenessThreshold>(), provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<ReadCatalogueUseCase>();
        services.TryAddSingleton<ReadApiChangesUseCase>();
        // EP-003-S08: the migration guides of the breaking changes, reviewed by the owner team (FR-304).
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IMigrationGuideJournalGateway>(provider => new DatabaseMigrationGuideJournal(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IMigrationGuideJournalGateway>(_ => new FileMigrationGuideJournal(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IKeptMigrationGuideReviewsGateway>(provider => provider.GetRequiredService<IMigrationGuideJournalGateway>());
        services.TryAddSingleton<ReviewMigrationGuidesUseCase>();
        services.TryAddSingleton<AcceptMigrationGuideUseCase>();
        services.TryAddSingleton<RejectMigrationGuideUseCase>();
        services.TryAddSingleton<ReadMigrationGuidesUseCase>();
        // EP-003-S10: the calendar of a new version, the dates of its old version announced by the owner team (FR-305).
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IServiceEndJournalGateway>(provider => new DatabaseServiceEndJournal(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IServiceEndJournalGateway>(_ => new FileServiceEndJournal(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton(provider => (IKeptServiceEndsGateway)provider.GetRequiredService<IServiceEndJournalGateway>());
        services.TryAddSingleton<AnnounceServiceEndUseCase>();
        services.TryAddSingleton<ReadApiCalendarUseCase>();
        // A5.2: the visibility of each API, chosen by its owner team, the decisions journaled.
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IApiVisibilityJournalGateway>(provider => new DatabaseVisibilityJournal(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IApiVisibilityJournalGateway>(_ => new FileVisibilityJournal(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton(provider => (IKeptVisibilitiesGateway)provider.GetRequiredService<IApiVisibilityJournalGateway>());
        services.TryAddSingleton<ChooseApiVisibilityUseCase>();
        services.TryAddSingleton<ReadApiVisibilityUseCase>();
        services.TryAddSingleton<CheckApiSeenUseCase>();
        services.TryAddSingleton<CheckApiFollowedUseCase>();
        // The guides the teams write beside their contracts, read in their repositories at each pass (PRD of the portal, §12).
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IApiGuidesStoreGateway>(provider => new ApiGuidesStore(new ApiDocumentRows(provider.GetRequiredService<IStateDatabase>(), ApiGuidesStore.Table)));
        }

        services.TryAddSingleton<IApiGuidesStoreGateway>(_ => new ApiGuidesStore(new ApiDocumentFiles(StoresModule.DecisionsDirectoryOf(configuration), ApiGuidesStore.Folder)));
        services.TryAddSingleton<IKeptApiGuidesGateway>(provider => provider.GetRequiredService<IApiGuidesStoreGateway>());
        services.TryAddSingleton<IGuideFoldersGateway>(provider => new ForgeGuideFolders(
            WholeOwnedOf(provider), ForgesModule.FilesForgesOf(provider.GetRequiredService<GitHubAccess>(), provider.GetRequiredService<AzureDevOpsAccess>())));
        services.TryAddSingleton<KeepApiGuidesUseCase>();
        services.TryAddSingleton<ReadApiGuidesUseCase>();
        services.TryAddSingleton<ReadApiGuideUseCase>();
        // The card of the agent that serves an API, written beside its contract too, read at each pass (PRD of the portal, §12).
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IAgentCardsStoreGateway>(provider => new AgentCardsStore(new ApiDocumentRows(provider.GetRequiredService<IStateDatabase>(), AgentCardsStore.Table)));
        }

        services.TryAddSingleton<IAgentCardsStoreGateway>(_ => new AgentCardsStore(new ApiDocumentFiles(StoresModule.DecisionsDirectoryOf(configuration), AgentCardsStore.Folder)));
        services.TryAddSingleton<IKeptAgentCardsGateway>(provider => provider.GetRequiredService<IAgentCardsStoreGateway>());
        services.TryAddSingleton<IAgentCardReaderGateway, AgentCardReader>();
        services.TryAddSingleton<IAgentCardFilesGateway>(provider => new ForgeAgentCardFiles(
            WholeOwnedOf(provider), ForgesModule.FilesForgesOf(provider.GetRequiredService<GitHubAccess>(), provider.GetRequiredService<AzureDevOpsAccess>())));
        services.TryAddSingleton<KeepAgentCardsUseCase>();
        services.TryAddSingleton<ReadAgentCardUseCase>();
        services.TryAddSingleton<ReadRawAgentCardUseCase>();
        // EP-005-S06 (FR-502): the recette address of each API, declared by its owner team, the decisions journaled.
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IRecetteJournalGateway>(provider => new DatabaseRecetteJournal(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IRecetteJournalGateway>(_ => new FileRecetteJournal(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton(provider => (IKeptRecettesGateway)provider.GetRequiredService<IRecetteJournalGateway>());
        services.TryAddSingleton<DecideApiRecetteUseCase>();
        services.TryAddSingleton<ReadApiRecetteUseCase>();
        // A5.2: the « public » view of the catalogue, written at each pass and after each decision, read without signing in.
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IPublicCatalogueStoreGateway>(provider => new DatabasePublicCatalogueStore(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IPublicCatalogueStoreGateway>(_ => new FilePublicCatalogueStore(StoresModule.DecisionsDirectoryOf(configuration)));
        // Read without the APIs no team owns now (A4.2), whatever the last projection wrote.
        services.TryAddSingleton<IKeptPublicCatalogueGateway>(provider => new PublicViewOfOwnedApis(
            (IKeptPublicCatalogueGateway)provider.GetRequiredService<IPublicCatalogueStoreGateway>(), provider.GetRequiredService<IApisShownOutsideGateway>()));
        services.TryAddSingleton<IPublicContentSources, PublicContentSources>();
        services.TryAddSingleton(provider => new ProjectPublicCatalogueUseCase(WrittenForPartnersOf(provider), provider.GetRequiredService<IPublicContentSources>(),
            provider.GetRequiredService<IKeptVisibilitiesGateway>(), provider.GetRequiredService<IKeptPartnerDecisionsGateway>(), provider.GetRequiredService<IPublicCatalogueStoreGateway>()));
        services.TryAddSingleton<ReadPublicCatalogueUseCase>();
        services.TryAddSingleton<ReadPublicApiUseCase>();
        services.TryAddSingleton<WritePublicCatalogueIndexUseCase>();
        services.TryAddSingleton<WritePublicApiContextUseCase>();
        // EP-006-S16 (FR-603): the partner companies, those the settings seed (foundry.partners, one that cannot be read stops
        // the start) and those an administrator declares, changes and withdraws, each decision traced in a journal.
        var seeded = SeededPartners.Of(configuration);
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton(provider => new KnownPartnerCompanies(
                seeded, new DatabasePartnerCompanyJournal(provider.GetRequiredService<IStateDatabase>()), provider.GetRequiredService<TimeProvider>()));
        }

        services.TryAddSingleton(provider => new KnownPartnerCompanies(
            seeded, new FilePartnerCompanyJournal(StoresModule.DecisionsDirectoryOf(configuration)), provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<IPartnerCompanyJournalGateway>(provider => provider.GetRequiredService<KnownPartnerCompanies>());
        services.TryAddSingleton<IRecentPartnerCompaniesGateway>(provider => provider.GetRequiredService<KnownPartnerCompanies>());
        services.TryAddSingleton<IPartnerCompaniesGateway>(provider => provider.GetRequiredService<IPartnerCompanyJournalGateway>());
        services.TryAddSingleton<DeclarePartnerCompanyUseCase>();
        services.TryAddSingleton<ChangePartnerCompanyUseCase>();
        services.TryAddSingleton<WithdrawPartnerCompanyUseCase>();
        services.TryAddSingleton<IPartnerCompanyFilesGateway, PartnerCompanyFiles>();
        services.TryAddSingleton<IPartnerImportSources, PartnerImportSources>();
        services.TryAddSingleton<ExportPartnerCompanyUseCase>();
        services.TryAddSingleton<ImportPartnerCompanyUseCase>();
        services.TryAddSingleton<ReadPartnerCompanyImportUseCase>();
        services.TryAddSingleton<ListPartnerCompaniesUseCase>();
        services.TryAddSingleton<ReadPartnerPortalUseCase>();
        services.TryAddSingleton<ReadPartnerSignInUseCase>();
        // EP-006-S01: the APIs an owner team opens to a named partner company, traced in a journal (FR-601), and the view of
        // the catalogue of each partner company, written by its own pass.
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IPartnerDecisionJournalGateway>(provider => new DatabasePartnerDecisionJournal(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<IPartnerCatalogueStoreGateway>(provider => new DatabasePartnerCatalogueStore(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<IPartnerMockStoreGateway>(provider => new DatabasePartnerMockStore(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<ISandboxRepositoryJournalGateway>(provider => new DatabaseSandboxRepositoryJournal(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IPartnerDecisionJournalGateway>(_ => new FilePartnerDecisionJournal(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IKeptPartnerDecisionsGateway>(provider => provider.GetRequiredService<IPartnerDecisionJournalGateway>());
        services.TryAddSingleton<IPartnerCatalogueStoreGateway>(_ => new FilePartnerCatalogueStore(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IKeptPartnerCataloguesGateway>(provider => new PartnerViewsOfOwnedApis(
            provider.GetRequiredService<IPartnerCatalogueStoreGateway>(), provider.GetRequiredService<IApisShownOutsideGateway>()));
        services.TryAddSingleton<DecidePartnerOpeningUseCase>();
        services.TryAddSingleton<AnswerPartnerProposalUseCase>();
        // EP-006-S03 (FR-602): what the owner team masks from every partner, in the same journal.
        services.TryAddSingleton<DecidePartnerMaskUseCase>();
        services.TryAddSingleton<ReadPartnerOpeningsUseCase>();
        services.TryAddSingleton<ReadMaskablePartsUseCase>();
        services.TryAddSingleton<ListTeamPartnerDecisionsUseCase>();
        services.TryAddSingleton(provider => (IKeptConsumersGateway)provider.GetRequiredService<IApiOperationsStoreGateway>());
        services.AddGivenSpaceNames(configuration);
        services.TryAddSingleton<IPartnerContentSources, PartnerContentSources>();
        services.TryAddSingleton(provider => new ProjectPartnerCataloguesUseCase(WrittenForPartnersOf(provider), provider.GetRequiredService<IPartnerContentSources>(),
            provider.GetRequiredService<IKeptPartnerDecisionsGateway>(), provider.GetRequiredService<IPartnerCompaniesGateway>(), provider.GetRequiredService<IPartnerCatalogueStoreGateway>()));
        // EP-006-S04 (FR-604): the mock of each partner company, written from the open part alone, proposed to the sandbox
        // repository an administrator declares, whose CI imports it into Microcks.
        services.TryAddSingleton<IPartnerMockStoreGateway>(_ => new FilePartnerMockStore(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IKeptPartnerMocksGateway>(provider => provider.GetRequiredService<IPartnerMockStoreGateway>());
        services.TryAddSingleton<ISandboxRepositoryJournalGateway>(_ => new FileSandboxRepositoryJournal(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IKeptSandboxRepositoryGateway>(provider => provider.GetRequiredService<ISandboxRepositoryJournalGateway>());
        services.TryAddSingleton(provider => (IKeptContractTextsGateway)provider.GetRequiredService<IApiOperationsStoreGateway>());
        // The contracts the passes kept, and what a person is to an API, published for the scores of the contracts.
        services.TryAddSingleton<IKeptContracts>(provider => new KeptContracts(WholeCatalogueOf(provider), provider.GetRequiredService<IKeptContractTextsGateway>()));
        services.TryAddSingleton<IAgentCardStates, AgentCardStates>();
        services.TryAddSingleton<IApiReaders, ApiReaders>();
        services.TryAddSingleton<IApiCoverages, ApiCoverages>();
        services.TryAddSingleton<IPartnerMockContracts, YamlPartnerMockContracts>();
        services.TryAddSingleton(_ => new MicrocksPartnerMocks(MicrocksReadsOf(configuration)));
        services.TryAddSingleton<IPartnerMockProjectionSources, PartnerMockProjectionSources>();
        services.TryAddSingleton<IPartnerMockPublicationSources, PartnerMockPublicationSources>();
        services.TryAddSingleton<IPartnerMockStandingSources, PartnerMockStandingSources>();
        // The mock of an API deleted stays the one written (A2.9), even when a new version is imported: nothing of it is proposed to the sandbox repository.
        services.TryAddSingleton(provider => new ProjectPartnerMocksUseCase(WrittenForPartnersOf(provider), provider.GetRequiredService<IPartnerMockProjectionSources>(),
            provider.GetRequiredService<IKeptPartnerDecisionsGateway>(), provider.GetRequiredService<IPartnerCompaniesGateway>(), provider.GetRequiredService<IPartnerMockStoreGateway>()));
        services.TryAddSingleton<PublishPartnerMocksUseCase>();
        services.TryAddSingleton<ReadPartnerMocksUseCase>();
        services.TryAddSingleton<DeclareSandboxRepositoryUseCase>();
        services.TryAddSingleton<ReadSandboxRepositoryUseCase>();
        services.TryAddSingleton<ReadPartnerCatalogueUseCase>();
        services.TryAddSingleton<ReadPartnerApiUseCase>();
        services.TryAddSingleton<ReadPartnerChangesUseCase>();
        services.TryAddSingleton<SearchPartnerCatalogueUseCase>();
        services.TryAddSingleton<ReadPartnerOperationUseCase>();
        services.TryAddSingleton<WritePartnerOperationContextUseCase>();
        services.TryAddSingleton<WritePartnerIndexUseCase>();
        // EP-003-S11: the calls of each version by calling service, counted at each pass, and the teams migrated.
        services.TryAddSingleton<ProjectVersionCallsUseCase>();
        services.TryAddSingleton<ReadTeamMigrationsUseCase>();
        // EP-001-S04: the page of an operation, its fields, types and rules, and the address of the mock of its API.
        services.TryAddSingleton<IContractDescriptions, YamlContractDescriptions>();
        services.TryAddSingleton<IContractOperations, ContractOperationsDescriptions>();
        services.TryAddSingleton<IDesignImportedContractTexts, ImportedContractTextsOfDesign>();
        // EP-001-S24: the operations Microcks serves for an Events API, read by Test design, listed on the page of the API.
        services.TryAddSingleton(_ => MicrocksEventOperationsOf(configuration));
        services.TryAddSingleton<IDesignEventOperations, EventOperationsOfDesign>();
        services.TryAddSingleton(_ => MicrocksEventContractsOf(configuration));
        services.TryAddSingleton<IDesignEventContracts, EventContractsOfDesign>();
        // The channels of its AsyncAPI contract, described by Contract governance, kept beside its operations and read by the page of a channel.
        services.TryAddSingleton<IChannelDescriptions, YamlChannelDescriptions>();
        services.TryAddSingleton<IContractChannels, ContractChannelsDescriptions>();
        services.TryAddSingleton(provider => (IKeptEventChannelsGateway)provider.GetRequiredService<IApiOperationsStoreGateway>());
        // The examples Microcks holds of its messages and where it sends them, kept beside its channels.
        services.TryAddSingleton(_ => MicrocksEventMocksOf(configuration));
        services.TryAddSingleton<IDesignEventMocks, EventMocksOfDesign>();
        services.TryAddSingleton(provider => new ReadEventChannelUseCase(provider.GetRequiredService<IKeptCatalogueGateway>(), provider.GetRequiredService<IKeptApiOperationsGateway>(),
            provider.GetRequiredService<IKeptEventChannelsGateway>(), MocksOf(configuration), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton<ListEventChannelsUseCase>();
        // The queries and the mutations Microcks serves for a GraphQL API, read by Test design, and its schema, described by Contract governance.
        services.TryAddSingleton(_ => MicrocksGraphQlOf(configuration));
        services.TryAddSingleton<IDesignGraphQl, GraphQlOfDesign>();
        services.TryAddSingleton<IGraphQlDescriptions, GraphQlSchemaDescriptions>();
        services.TryAddSingleton<IContractGraphQl, ContractGraphQlDescriptions>();
        services.TryAddSingleton(provider => (IKeptGraphQlGateway)provider.GetRequiredService<IApiOperationsStoreGateway>());
        services.TryAddSingleton<ListGraphQlOperationsUseCase>();
        services.TryAddSingleton(provider => new ReadGraphQlOperationUseCase(provider.GetRequiredService<IKeptCatalogueGateway>(), provider.GetRequiredService<IKeptApiOperationsGateway>(),
            provider.GetRequiredService<IKeptGraphQlGateway>(), MocksOf(configuration), provider.GetRequiredService<IUserAuthorization>()));
        // The methods Microcks serves for a gRPC service and its contract, read by Test design, and described by Contract governance.
        services.TryAddSingleton(_ => MicrocksGrpcOf(configuration));
        services.TryAddSingleton<IDesignGrpc, GrpcOfDesign>();
        services.TryAddSingleton<IGrpcDescriptions, GrpcDescriptions>();
        services.TryAddSingleton<IContractGrpc, ContractGrpcDescriptions>();
        services.TryAddSingleton(provider => (IKeptGrpcGateway)provider.GetRequiredService<IApiOperationsStoreGateway>());
        services.TryAddSingleton<ListGrpcMethodsUseCase>();
        var microcks = new MicrocksAddresses(MocksOf(configuration), GrpcMockSettings.AddressOf(configuration));
        services.TryAddSingleton(provider => new ReadGrpcMethodUseCase(provider.GetRequiredService<IKeptCatalogueGateway>(), provider.GetRequiredService<IKeptApiOperationsGateway>(),
            provider.GetRequiredService<IKeptGrpcGateway>(), microcks, provider.GetRequiredService<IUserAuthorization>()));
        // The contract a person downloads is read as them (PRD-access A1.5), as that of a REST API.
        services.TryAddSingleton<IEventContractTextsGateway>(provider => new EventContractTexts(
            new EventContractsOfDesign(MicrocksEventContractsOf(configuration, provider.GetService<PersonMicrocksToken>()))));
        services.TryAddSingleton<ISchemaTextsGateway>(provider => new SchemaTexts(
            new GraphQlOfDesign(MicrocksGraphQlOf(configuration, provider.GetService<PersonMicrocksToken>())),
            new GrpcOfDesign(MicrocksGrpcOf(configuration, provider.GetService<PersonMicrocksToken>()))));
        // The contract a person asks for is read as them (PRD-access A1.5); the pass that describes the operations reads what Microcks holds of every API.
        services.TryAddSingleton<IApiContractTextsGateway>(provider => TextsReadIn(provider.GetRequiredService<IMicrocksContractsGateway>(), provider));
        // EP-001-S11: the calls of each operation and of each field of its request, counted by Test design from the counts
        // of every replica, as AddDesignModule keeps them.
        services.TryAddSingleton<IDesignOperationTraffic, OperationTrafficOfDesign>();
        services.TryAddSingleton<IOperationTrafficGateway, TestDesignOperationTraffic>();
        // EP-001-S08: the request of each example Microcks imported, read by Test design, kept beside the operations for the
        // trial of the page; the trial relayed by the server to the mock of the API in the Microcks it reaches.
        services.TryAddSingleton(_ => MicrocksExampleRequestsOf(configuration));
        services.TryAddSingleton<IDesignImportedExampleRequests, ImportedExampleRequestsOfDesign>();
        services.TryAddSingleton<IExampleRequestsGateway, TestDesignExampleRequests>();
        services.TryAddSingleton<IMicrocksMocksGateway>(_ => new MicrocksMocks(DesignModule.MicrocksTimeoutOf(configuration)));
        services.TryAddSingleton(provider => new TryExampleOnMockUseCase(
            provider.GetRequiredService<IKeptCatalogueGateway>(), provider.GetRequiredService<IKeptApiOperationsGateway>(),
            ServerMicrocksOf(configuration), provider.GetRequiredService<IMicrocksMocksGateway>(), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new ProjectApiOperationsUseCase(
            provider.GetRequiredService<ICatalogueStoreGateway>(), TextsReadIn(WholeMicrocksOf(provider), provider), provider.GetRequiredService<IApiOperationsStoreGateway>(),
            provider.GetRequiredService<IOperationTrafficGateway>(), provider.GetRequiredService<IExampleRequestsGateway>()));
        services.TryAddSingleton(provider => new ReadApiOperationUseCase(
            provider.GetRequiredService<IKeptCatalogueGateway>(), provider.GetRequiredService<IKeptApiOperationsGateway>(),
            provider.GetRequiredService<CatalogueFreshness>(), MocksOf(configuration), provider.GetRequiredService<IUserAuthorization>()));
        // EP-002-S01: the context of an operation for an agent, the page of the operation written in Markdown.
        services.TryAddSingleton<IOperationContextWording, MessagesOperationContextWording>();
        services.TryAddSingleton<WriteOperationContextUseCase>();
        // EP-002-S02: the context of an API for an agent, and the index of the catalogue that points to each one.
        services.TryAddSingleton<WriteApiContextUseCase>();
        services.TryAddSingleton<WriteChangesContextUseCase>();
        services.TryAddSingleton<WriteGuidesContextUseCase>();
        services.TryAddSingleton<WriteGuideContextUseCase>();
        services.TryAddSingleton<WriteCatalogueIndexUseCase>();
        services.TryAddSingleton<ReadProposedContractUseCase>();
        // EP-004-S02: the contract in force served to a typed client's generator, its only server the mock of the API as the
        // browser reaches it (Q2), so that the client aims at the mock by default.
        services.TryAddSingleton<IMockServedContracts, YamlMockServedContracts>();
        // EP-007: the owner team of an API and its contract in force, for the initialisation of its SDK repository.
        services.TryAddSingleton<IOwnedContracts>(provider => new OwnedContracts(provider.GetRequiredService<IKeptCatalogueGateway>(),
            provider.GetRequiredService<IApiContractTextsGateway>(), provider.GetRequiredService<IMockServedContracts>(), MocksOf(configuration)));
        services.TryAddSingleton(provider => new ReadClientContractUseCase(
            provider.GetRequiredService<IKeptCatalogueGateway>(), provider.GetRequiredService<IApiContractTextsGateway>(),
            provider.GetRequiredService<IMockServedContracts>(), MocksOf(configuration), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new DownloadContractUseCase(
            provider.GetRequiredService<IKeptCatalogueGateway>(), provider.GetRequiredService<IApiContractTextsGateway>(),
            provider.GetRequiredService<IEventContractTextsGateway>(), provider.GetRequiredService<ISchemaTextsGateway>(), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton<IUncommentedContracts, YamlUncommentedContracts>();
        services.TryAddSingleton<ReadContractTextUseCase>();
        services.TryAddSingleton<IWrittenContracts, WrittenContracts>();
        // EP-006-S10: the contract open to a partner company, for the client its people generate, at the address they reach.
        var partnerMocks = PartnerMockSettings.AddressOf(configuration);
        services.TryAddSingleton<IPartnerClientContractSources, PartnerClientContractSources>();
        services.TryAddSingleton(provider => new ReadPartnerClientContractUseCase(
            provider.GetRequiredService<IPartnerClientContractSources>(), provider.GetRequiredService<IMockServedContracts>(), partnerMocks,
            provider.GetRequiredService<IUserAuthorization>()));
        // EP-001-S07: the examples reviewed and delivered of each API, through the delivered examples journal of every team space;
        // EP-001-S13: each with its last test, in the last reading of Microcks kept (AddMicrocksReading below).
        services.TryAddSingleton<IProposedApis, ProposedApiList>();
        services.TryAddSingleton<IMergedExamples, MergedExampleList>();
        services.TryAddSingleton<IMergedExamplesGateway, ProposalMergedExamples>();
        services.TryAddSingleton<ProjectApiExamplesUseCase>();
        // EP-001-S12: the examples of every team space read in Microcks, which the pass of the projection runs first, and the
        // reading kept, which the examples above read (TryAdd: the proposals compose them too).
        ProposalModule.AddMicrocksReading(services, configuration);
        // EP-003-S03: the replay of each version proposed, its examples read in Microcks, its pull request opened by the forges
        // that deliver the proposals, in the language of the owner team.
        // Nothing is proposed to the repository of an API deleted from the catalogue (A2.9).
        services.TryAddSingleton<IReplayExamplesGateway>(provider => new ReplayExamplesWithoutDeleted(new MicrocksReplayExamples(MicrocksReadsOf(configuration)), provider.GetRequiredService<IDeletedApis>()));
        services.TryAddSingleton<IReplayPullRequestsGateway>(provider =>
        {
            var forge = provider.GetRequiredService<IPullRequestForgeGateway>();
            var updates = provider.GetRequiredService<IForgePullRequestUpdates>();
            return new ForgeReplayPullRequests(
                async (delivery, token) => await ReplayOpenedAsync(forge, delivery, token).ConfigureAwait(false),
                forge.AddressOfAsync,
                async (delivery, token) => await ReplayRewrittenAsync(updates, delivery, token).ConfigureAwait(false),
                provider.GetRequiredService<IRepositoryPullRequestsGateway>(),
                provider.GetRequiredService<ITeamSpaceSettings>());
        });
        // EP-003-S04: the traffic samples of each operation the version touches, drawn by Test design from the traffic the
        // replica keeps, their masked values replaced, and the calls every replica counted.
        services.TryAddSingleton<IDesignTrafficSamples, TrafficSamplesOfDesign>();
        services.TryAddSingleton<IReplayTraffic, TestDesignReplayTraffic>();
        services.TryAddSingleton<PrepareVersionReplaysUseCase>();
        // EP-003-S05: the last replay test the team's CI launched in Microcks against the mock of each version replayed, read only.
        services.TryAddSingleton<IReplayTestsGateway>(_ => new MicrocksReplayTests(MicrocksReadsOf(configuration)));
        services.TryAddSingleton<ProjectReplayTestsUseCase>();
        // EP-003-S06: the notices to the teams whose declared services call an operation a proposed version breaks, kept in
        // their team space (FR-303).
        services.TryAddSingleton<ITeamServiceFilesGateway>(_ => new FileSystemTeamServices(TeamSpaceModule.TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamSpaceServices, TeamSpaceServices>();
        services.TryAddSingleton<ITeamNameFilesGateway>(_ => new FileSystemTeamNames(TeamSpaceModule.TeamSpacesDirectoryOf(configuration)));
        services.AddTeamBindings(configuration);
        services.TryAddSingleton<ITeamSpaceNames, TeamSpaceNames>();
        services.TryAddSingleton<ITeamSubscriptionFilesGateway>(_ => new FileSystemTeamSubscriptions(TeamSpaceModule.TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamSpaceSubscriptions, TeamSpaceSubscriptions>();
        // A2.2: nothing a team space archived declares.
        services.AddSpaceArchives(configuration);
        services.TryAddSingleton<IConsumerTeamsGateway>(provider =>
        {
            var declared = new DeclarationsOfOpenSpaces(provider.GetRequiredService<ITeamSpaceServices>(), provider.GetRequiredService<ITeamSpaceSubscriptions>(), provider.GetRequiredService<IArchivedSpaces>());
            return new TeamContextConsumerTeams(declared, declared);
        });
        // EP-003-S07: the teams subscribed by declaration beside each changed operation (FR-303).
        services.TryAddSingleton<ReadApiSubscriptionsUseCase>();
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IConsumerNoticesGateway>(provider => new DatabaseConsumerNotices(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IConsumerNoticesGateway>(_ => new FileConsumerNotices(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IKeptConsumerNoticesGateway>(provider => new NoticesOfOwnedApis(
            provider.GetRequiredService<IConsumerNoticesGateway>(), new UnownedOrDeletedApis(provider.GetRequiredService<IUnownedApis>(), provider.GetRequiredService<IDeletedApis>())));
        services.TryAddSingleton<NotifyConsumerTeamsUseCase>();
        services.TryAddSingleton<ReadConsumerNoticesUseCase>();
        // EP-001-S05: the search of the catalogue, on the index of the internal view kept in memory.
        services.TryAddSingleton<ISearchedApisSources, SearchedApisSources>();
        services.TryAddSingleton<SearchCatalogueUseCase>();
        return services;
    }

    /// <summary>The catalogue the last pass kept, the APIs deleted from it included (A2.9), with the private APIs of the journal of the visibility (A5.2).</summary>
    private static VisibleKeptCatalogue WholeCatalogueOf(IServiceProvider provider) =>
        new(provider.GetRequiredService<ICatalogueStoreGateway>(), provider.GetRequiredService<IKeptVisibilitiesGateway>());

    private static CatalogueWrittenForPartners WrittenForPartnersOf(IServiceProvider provider) => new(WholeCatalogueOf(provider), provider.GetRequiredService<IDeletedApis>());

    private static IMicrocksContractsGateway WholeMicrocksOf(IServiceProvider provider) => ContractsWithoutDeleted.WholeOf(provider.GetRequiredService<IMicrocksContractsGateway>());

    private static OwnedApisOfDesign WholeOwnedOf(IServiceProvider provider) =>
        new(new OwnedApis(WholeMicrocksOf(provider), provider.GetRequiredService<ITeamHoldings>(), provider.GetRequiredService<IContractReaderGateway>()));

    private static ImportedContractTextsOfDesign WholeTextsOf(IServiceProvider provider) => new(WholeMicrocksOf(provider));

    private static TextsWithGrpc TextsReadIn(IMicrocksContractsGateway microcks, IServiceProvider provider) =>
        new(new TextsWithGraphQl(new TextsWithEventMocks(new TextsWithEventContracts(new PublishedContractTexts(new ImportedContractTextsOfDesign(microcks), provider.GetRequiredService<IContractOperations>(),
            provider.GetRequiredService<IDesignEventOperations>()), provider.GetRequiredService<IDesignEventContracts>(), provider.GetRequiredService<IContractChannels>()),
            provider.GetRequiredService<IDesignEventMocks>()), provider.GetRequiredService<IDesignGraphQl>(), provider.GetRequiredService<IContractGraphQl>()),
            provider.GetRequiredService<IDesignGrpc>(), provider.GetRequiredService<IContractGrpc>());

    /// <summary>
    /// The pass of the projection the host runs: the examples read in Microcks first (FR-104, EP-001-S12), so that the
    /// examples the catalogue keeps carry the last tests of this same pass (EP-001-S13), then the catalogue, the delivered
    /// examples and the operations of each API it listed (FR-103), then the « public » view of the catalogue from the internal view kept, even when this pass failed (A5.2), then the traffic counts of every replica summed (FR-102,
    /// FR-103), then the guides and the agent cards the teams wrote beside their contracts read in their repositories, then what Microcks holds kept, for the traffic counted while it does not answer (each of its contracts is read: a slow Microcks delays none of the steps before), all under the projection lock: one replica at a time, a pass that finds it held is skipped, and in
    /// <c>postgresql</c> mode one pass per interval for the instance, a pass whose interval had one already skipped too
    /// (<see cref="ICatalogueProjectionSlots"/>). Microcks out of
    /// reach keeps the last reading, with its date, and does not keep the catalogue from being projected nor the counts from
    /// being summed; a failure of the catalogue does not keep the counts from being summed; the operations are kept only after
    /// a catalogue pass that succeeded. What another context does of the catalogue kept (<paramref name="following"/>: the SDK
    /// repositories follow the contracts in force, EP-007) comes last, whatever the steps before it did, and keeps none from
    /// being done.
    /// </summary>
    public static Func<PassId, CancellationToken, Task> ProjectionPassOf(IServiceProvider provider, params Func<PassId, CancellationToken, Task>[] following)
    {
        var projection = provider.GetRequiredService<ICatalogueProjectionLock>();
        var slots = provider.GetService<ICatalogueProjectionSlots>() ?? ICatalogueProjectionSlots.EveryPassRuns;
        var project = provider.GetRequiredService<ProjectCatalogueUseCase>();
        var delivered = provider.GetRequiredService<ProjectApiExamplesUseCase>();
        var replays = provider.GetRequiredService<PrepareVersionReplaysUseCase>();
        var replayTests = provider.GetRequiredService<ProjectReplayTestsUseCase>();
        var operations = provider.GetRequiredService<ProjectApiOperationsUseCase>();
        var notify = provider.GetRequiredService<NotifyConsumerTeamsUseCase>();
        var calls = provider.GetRequiredService<ProjectVersionCallsUseCase>();
        var published = provider.GetRequiredService<ProjectPublicCatalogueUseCase>();
        var sum = provider.GetRequiredService<SumTrafficCountsUseCase>();
        var examples = provider.GetRequiredService<ReadMicrocksExamplesUseCase>();
        var reading = provider.GetRequiredService<KeepMicrocksReadingUseCase>();
        var guides = provider.GetRequiredService<KeepApiGuidesUseCase>();
        var cards = provider.GetRequiredService<KeepAgentCardsUseCase>();
        // The calls are counted whatever failed for the operations of one API.
        var ofEachApi = StepsOf(
            async (pass, stopping) => await operations.HandleAsync(new ProjectApiOperationsCommand(pass), stopping),
            async (pass, stopping) => await calls.HandleAsync(new ProjectVersionCallsCommand(pass), stopping));
        var steps = StepsOf(
        [
            async (pass, stopping) => await examples.HandleAsync(new ReadMicrocksExamplesCommand(pass), stopping),
            ThenWhateverIsUncompared(
                (pass, stopping) => project.HandleAsync(new ProjectCatalogueCommand(pass), stopping),
                async (pass, stopping) =>
                {
                    await delivered.HandleAsync(new ProjectApiExamplesCommand(pass), stopping);
                    await replays.HandleAsync(new PrepareVersionReplaysCommand(pass), stopping);
                    await replayTests.HandleAsync(new ProjectReplayTestsCommand(pass), stopping);
                    await ofEachApi(pass, stopping);
                }),
            async (pass, stopping) => await published.HandleAsync(new ProjectPublicCatalogueCommand(pass), stopping),
            async (pass, stopping) => await notify.HandleAsync(new NotifyConsumerTeamsCommand(pass), stopping),
            async (pass, stopping) => await sum.HandleAsync(new SumTrafficCountsCommand(pass), stopping),
            async (pass, stopping) => await guides.HandleAsync(new KeepApiGuidesCommand(pass), stopping),
            async (pass, stopping) => await cards.HandleAsync(new KeepAgentCardsCommand(pass), stopping),
            async (pass, stopping) => await reading.HandleAsync(new KeepMicrocksReadingCommand(pass), stopping),
            .. following,
        ]);
        return (pass, stopping) => projection.AloneAsync(async token =>
        {
            if (await slots.TryClaimAsync(token))
            {
                await steps(pass, token);
            }
        }, stopping);
    }

    /// <summary>
    /// The projection, then what reads the catalogue it wrote, even when some proposed versions could not be compared, told after
    /// (<see cref="VersionsNotComparedException"/>); any other failure wrote nothing, and nothing follows.
    /// </summary>
    internal static Func<PassId, CancellationToken, Task> ThenWhateverIsUncompared(Func<PassId, CancellationToken, Task> projection, Func<PassId, CancellationToken, Task> following) => async (pass, stopping) =>
    {
        var told = Task.CompletedTask;
        try
        {
            await projection(pass, stopping);
        }
        catch (VersionsNotComparedException uncompared)
        {
            told = Task.FromException(uncompared);
        }

        await StepsOf(following, (_, _) => told)(pass, stopping);
    };

    /// <summary>
    /// These steps, run one after the other, each whatever the ones before it did; their failures, if any, are thrown at the
    /// end, together, in their order, as an <see cref="AggregateException"/>, so that none hides another. A stop of the host
    /// ends the pass at once.
    /// </summary>
    internal static Func<PassId, CancellationToken, Task> StepsOf(params Func<PassId, CancellationToken, Task>[] steps) => async (pass, stopping) =>
    {
        var failures = new List<Exception>();
        foreach (var step in steps)
        {
            try
            {
                await step(pass, stopping);
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception failed) when (failed is not (OutOfMemoryException or AccessViolationException))
            {
                failures.Add(failed);
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(failures);
        }
    };

    /// <summary>
    /// The Microcks whose mocks the browser reaches: <c>foundry.microcks.console-url</c>, else <c>foundry.microcks.url</c>;
    /// none when neither is an absolute address, and the page of an operation then shows no address of mock.
    /// </summary>
    private static Uri? MocksOf(IConfiguration configuration) =>
        MockSettings.Select(name => FoundrySettings.Text(configuration, name)?.Trim())
            .Select(written => Uri.TryCreate(written, UriKind.Absolute, out var address) ? address : null)
            .FirstOrDefault(address => address is not null);

    /// <summary>
    /// The Microcks whose mocks the server reaches, to relay the trial of an example (EP-001-S08): <c>foundry.microcks.url</c>;
    /// none when it is no absolute address, and the trial is then refused.
    /// </summary>
    private static Uri? ServerMicrocksOf(IConfiguration configuration) =>
        Uri.TryCreate(DesignModule.MicrocksUrlOf(configuration), UriKind.Absolute, out var address) ? address : null;

    /// <summary>
    /// The requests of the examples Microcks imported, read at <c>foundry.microcks.url</c> with Foundry's read-only service
    /// account within <c>foundry.microcks.timeout</c> (EP-001-S08); none without an address.
    /// </summary>
    private static IMicrocksExampleRequestsGateway MicrocksExampleRequestsOf(IConfiguration configuration) =>
        MicrocksReadsOf(configuration) is { } reads ? new MicrocksRestExampleRequests(reads) : new NoMicrocks();

    /// <summary>
    /// The operations Microcks serves for an Events API, read at <c>foundry.microcks.url</c> with Foundry's read-only service
    /// account within <c>foundry.microcks.timeout</c> (EP-001-S24); none without an address.
    /// </summary>
    private static IMicrocksEventOperationsGateway MicrocksEventOperationsOf(IConfiguration configuration) =>
        MicrocksReadsOf(configuration) is { } reads ? new MicrocksRestEventOperations(reads) : new NoMicrocks();

    /// <summary>The AsyncAPI contract Microcks holds for an Events API, read as its operations are.</summary>
    private static IMicrocksEventContractsGateway MicrocksEventContractsOf(IConfiguration configuration, PersonMicrocksToken? asking = null) =>
        MicrocksReadsOf(configuration, asking) is { } reads ? new MicrocksRestEventOperations(reads) : new NoMicrocks();

    /// <summary>The operations Microcks serves for a GraphQL API and its schema, read as the operations of an Events API are.</summary>
    private static IMicrocksGraphQlGateway MicrocksGraphQlOf(IConfiguration configuration, PersonMicrocksToken? asking = null) =>
        MicrocksReadsOf(configuration, asking) is { } reads ? new MicrocksRestGraphQl(reads) : new NoMicrocks();

    /// <summary>The methods Microcks serves for a gRPC service and its contract, read as the operations of an Events API are.</summary>
    private static IMicrocksGrpcGateway MicrocksGrpcOf(IConfiguration configuration, PersonMicrocksToken? asking = null) =>
        MicrocksReadsOf(configuration, asking) is { } reads ? new MicrocksRestGrpc(reads) : new NoMicrocks();

    /// <summary>The examples Microcks holds of the messages of an Events API and how it sends them, read as its operations are.</summary>
    private static IMicrocksEventMocksGateway MicrocksEventMocksOf(IConfiguration configuration) =>
        MicrocksReadsOf(configuration) is { } reads ? new MicrocksRestEventMocks(reads) : new NoMicrocks();

    /// <summary>
    /// The address of the replay pull request the forge opened; a forge that does not answer or refuses it is the catalogue's
    /// <see cref="CatalogueRepositoryUnavailableException"/>, so that the next pass tries again (EP-003-S03).
    /// </summary>
    private static async Task<Uri> ReplayOpenedAsync(IPullRequestForgeGateway forge, Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken)
    {
        try
        {
            return (await forge.OpenAsync(delivery, cancellationToken).ConfigureAwait(false)).Address;
        }
        catch (Exception refused) when (Refused(refused))
        {
            throw new CatalogueRepositoryUnavailableException(refused);
        }
    }

    /// <summary>
    /// The address of the replay pull request the forge rewrote, none when none is open from its branch (Q2); a forge that does
    /// not answer or refuses it is the catalogue's <see cref="CatalogueRepositoryUnavailableException"/>, so that the next
    /// pass tries again (EP-003-S03).
    /// </summary>
    private static async Task<Uri?> ReplayRewrittenAsync(IForgePullRequestUpdates updates, Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken)
    {
        try
        {
            return await updates.UpdateAsync(delivery, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception refused) when (Refused(refused))
        {
            throw new CatalogueRepositoryUnavailableException(refused);
        }
    }

    /// <summary>A forge that does not answer, or refuses the replay pull request whatever the reason: the next pass tries again.</summary>
    private static bool Refused(Exception refused) =>
        refused is ForgeUnavailableException or PullRequestRefusedException or PullRequestBranchExistsException or ForgePermissionMissingException
            or ForgeRulesRefusedException or ForgeRepositoryNotFoundException;

    /// <summary>
    /// The reads of the Microcks at <c>foundry.microcks.url</c>, with Foundry's read-only service account, within
    /// <c>foundry.microcks.timeout</c>; none without an address.
    /// </summary>
    private static MicrocksReads? MicrocksReadsOf(IConfiguration configuration, PersonMicrocksToken? asking = null)
    {
        if (DesignModule.MicrocksUrlOf(configuration) is not { } url)
        {
            return null;
        }

        return new MicrocksReads(new Uri(url), DesignModule.MicrocksTimeoutOf(configuration), DesignModule.MicrocksAccountOf(configuration), asking);
    }

    private static StalenessThreshold StalenessThresholdOf(IConfiguration configuration)
    {
        try
        {
            return new StalenessThreshold(FoundrySettings.Duration(configuration, StaleAfter, StandardStaleAfter));
        }
        catch (Exception unusable) when (unusable is FormatException or OverflowException or ArgumentException)
        {
            // Stryker disable once String : exception message
            throw new ArgumentException($"{StaleAfter} cannot be read: {unusable.Message}", nameof(configuration), unusable);
        }
    }
}
