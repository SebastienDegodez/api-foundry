using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.Traffic;
using Foundry.SharedKernel.Events;
using Foundry.Toolkit.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Composition of the team space routes (EP-014-S02): the settings, the first launch, the team folder and its pull requests,
/// the team memory, the skills, the values the traffic proposes to the dictionaries and the validation of an edited value.
/// Each team's <c>.foundry/</c> folder is read from disk by <see cref="FileSystemTeamFolder"/> under
/// <c>foundry.team-spaces.directory</c> (registered with <c>AddSingleton</c>: the real adapter overrides any placeholder
/// composed before it); the company's and each team's skills by <see cref="FileSystemTeamSkills"/> under the same directory;
/// the forges by <see cref="ForgesModule"/>; the team bindings by <see cref="RepositoryJournal"/>; the team memory and
/// first-launch journals by <see cref="FileMemoryJournal"/> and <see cref="FileSetupJournal"/> beside the decisions, or by their
/// database adapters (SQLite or PostgreSQL) as <c>foundry.storage.mode</c> says. Each port
/// is registered with <c>TryAdd</c> so that an adapter composed first (a test double) takes its place. Needs Traffic
/// observation (<c>AddTrafficModule</c>) for the exchanges the dictionary proposals read through
/// <see cref="ObservedTrafficExchanges"/>.
/// </summary>
public static class TeamSpaceModule
{
    private const string TeamSpacesDirectory = "foundry.team-spaces.directory";

    public static IServiceCollection AddTeamSpaceModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddForgesModule(configuration);
        AddAdapters(services, configuration);
        AddUseCases(services);
        return services;
    }

    /// <summary>
    /// The team space settings read from the <c>.foundry/</c> folder under <paramref name="directory"/>, for a host that
    /// composes by hand (the command line) and holds no adapter of its own.
    /// </summary>
    public static ITeamSpaceSettings SettingsOf(string directory)
    {
        var folder = new FileSystemTeamFolder(directory);
        return new TeamSpaceSettings(folder, folder);
    }

    /// <summary>The audit rules the team spaces under <paramref name="directory"/> wrote, for a host that composes by hand (the command line).</summary>
    public static ITeamSpaceAuditRules AuditRulesOf(string directory) => new TeamSpaceAuditRules(new FileSystemTeamAuditRules(directory));

    private static void AddAdapters(IServiceCollection services, IConfiguration configuration)
    {
        services.AddTeamFolder(configuration);
        AddJournals(services, configuration);
        services.AddTeamBindings(configuration);
        services.TryAddSingleton<IPullRequestLanguagesGateway, TeamFolderPullRequestLanguages>();
        services.TryAddSingleton<ITeamFolderWording, MessagesTeamFolderWording>();
        services.TryAddSingleton<ITeamSpaceFoldersGateway>(_ => new FileSystemTeamSpaceFolders(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamSkillFilesGateway>(_ => new FileSystemTeamSkills(TeamSpacesDirectoryOf(configuration)));
    }

    /// <summary>
    /// The memory journal and the first-launch journal: beside the decisions, or with <c>foundry.storage.mode</c>
    /// <c>sqlite</c> in the SQLite database of the instance, or <c>postgresql</c> in the PostgreSQL database every replica
    /// shares (<see cref="StateStorageModule"/>), whatever the order of the compositions.
    /// </summary>
    private static void AddJournals(IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IMemoryJournalGateway>(provider =>
                new DatabaseMemoryJournal(provider.GetRequiredService<IStateDatabase>(), provider.GetService<TimeProvider>() ?? TimeProvider.System));
            services.TryAddSingleton<ISetupJournalGateway>(provider =>
                new DatabaseSetupJournal(provider.GetRequiredService<IStateDatabase>(), provider.GetService<TimeProvider>() ?? TimeProvider.System));
            return;
        }

        services.TryAddSingleton<IMemoryJournalGateway>(provider =>
            new FileMemoryJournal(StoresModule.DecisionsDirectoryOf(configuration), provider.GetService<TimeProvider>() ?? TimeProvider.System));
        services.TryAddSingleton<ISetupJournalGateway>(provider =>
            new FileSetupJournal(StoresModule.DecisionsDirectoryOf(configuration), provider.GetService<TimeProvider>() ?? TimeProvider.System));
    }

    private static void AddUseCases(IServiceCollection services)
    {
        services.TryAddSingleton<ITeamRepositoryReads, TeamRepositoryReads>();
        services.TryAddSingleton<ITeamSpaceRepositoryReads, TeamSpaceRepositoryReads>();
        services.TryAddSingleton<IProposalRepositoryReads, ProposalRepositoryReads>();
        // E4.2: the team memory learns each correction of a proposal, through the domain event Proposal publishes after its commit.
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IDomainEventHandler<ProposalItemCorrected>, RememberProposalCorrectionHandler>());
        services.TryAddSingleton<ITeamSpaceRepositoryOwners, TeamSpaceRepositoryOwners>();
        services.TryAddSingleton<IDeclaredTeamSpaces, DeclaredTeamSpaces>();
        services.TryAddSingleton<ITeamSpaceSettings, TeamSpaceSettings>();
        services.TryAddSingleton<ITeamDictionaries, TeamDictionaryFiles>();
        services.TryAddSingleton<ITeamSpaceDiscards, TeamSpaceDiscards>();
        // One journal, one instance per process: the read port is the same instance as the gateway.
        services.TryAddSingleton<IKeptMemoryGateway>(provider => provider.GetRequiredService<IMemoryJournalGateway>());
        services.TryAddSingleton<ITeamSpaceMemory, TeamSpaceMemory>();
        services.TryAddSingleton<DiscardTeamValueUseCase>();
        services.TryAddSingleton<ITeamValueDiscards, TeamValueDiscards>();

        // The repositories an administrator attaches to a team space (A2.8).
        services.TryAddSingleton(provider => new AttachRepositoryUseCase(
            provider.GetRequiredService<IRepositoryJournalGateway>(), provider.GetRequiredService<IKnownTeamSpaces>(), provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new DetachRepositoryUseCase(
            provider.GetRequiredService<IRepositoryJournalGateway>(), provider.GetRequiredService<IPartnerAccess>(), provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton<ListSpaceRepositoriesUseCase>();
        services.TryAddSingleton<ListSharedRepositoriesUseCase>();

        // The APIs an administrator assigns to a team space (A4.1). Scoped: they publish their decision through the scoped publisher.
        services.TryAddSingleton<IAssignmentSources>(provider => new AssignmentSources(
            provider.GetRequiredService<IKnownTeamSpaces>(), provider.GetRequiredService<IAssignableApis>(), provider.GetRequiredService<IKeptRepositoriesGateway>()));
        services.TryAddScoped(provider => new AssignApiUseCase(
            provider.GetRequiredService<IAssignmentJournalGateway>(), provider.GetRequiredService<IAssignmentSources>(), provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetRequiredService<IUserAuthorization>(), provider.GetRequiredService<IDomainEventPublisher>()));
        services.TryAddScoped(provider => new WithdrawApiAssignmentUseCase(
            provider.GetRequiredService<IAssignmentJournalGateway>(), provider.GetRequiredService<IAssignmentSources>(), provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetRequiredService<IUserAuthorization>(), provider.GetRequiredService<IDomainEventPublisher>()));
        services.TryAddSingleton<ListApiAssignmentsUseCase>();
        AddApiClaims(services);

        // Team space and first launch (E5.6).
        services.TryAddSingleton<RetrieveTeamSettingsUseCase>();
        services.TryAddSingleton<ListDictionariesUseCase>();
        services.TryAddSingleton<RetrieveTeamSetupUseCase>();
        services.TryAddSingleton<SetUpTeamSpaceUseCase>();
        // EP-003-S07: the subscriptions a team declares in its .foundry folder (FR-303).
        services.TryAddSingleton<ITeamSpaceSubscriptions, TeamSpaceSubscriptions>();
        services.TryAddSingleton(provider => new DeclareSubscriptionUseCase(provider.GetRequiredService<ITeamSubscriptionFilesGateway>(), provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton<WithdrawSubscriptionUseCase>();
        services.TryAddSingleton<IBranchFiles, DesignBranchFiles>();
        services.TryAddSingleton<IDesignRepositoryFiles, RepositoryFilesOfDesign>();
        services.TryAddSingleton<FindRepositoryContractsUseCase>();

        // Team folder and its pull requests (E5.3, E4.2, E4.7, PRD §19).
        services.TryAddSingleton<ITeamSpaceFolderTexts, TeamSpaceFolderTexts>();
        services.TryAddSingleton<ITeamFolderRevisionSources, TeamFolderRevisionSources>();
        services.TryAddSingleton<RetrieveTeamFolderUseCase>();
        services.TryAddSingleton<RetrieveSpaceSettingsUseCase>();
        services.TryAddSingleton<PreviewTeamFolderChangeUseCase>();
        services.TryAddProposalOwners();
        services.TryAddSingleton<IOpenTeamFolderSources, OpenTeamFolderSources>();
        services.TryAddSingleton<TryTeamFolderPullRequestUseCase>();
        // Scoped: it publishes the opening through the scoped publisher of the domain events.
        services.TryAddScoped<OpenTeamFolderPullRequestUseCase>();
        services.TryAddSingleton<RetrieveOpenedTeamFolderPullRequestUseCase>();

        // Team memory, skills and the values the traffic proposes (E4.1, E4.2, E4.7).
        services.TryAddSingleton<RetrieveTeamMemoryUseCase>();
        services.TryAddSingleton<DiscardLearnedValueUseCase>();
        services.TryAddSingleton<ITeamSpaceSkills, TeamSpaceSkills>();
        services.TryAddSingleton<ListTeamSkillsUseCase>();
        // The team context an agent reads through API Foundry MCP (FR-203, FR-205).
        services.TryAddSingleton<ReadTeamContextUseCase>();
        services.TryAddSingleton<IObservedExchanges, ObservedTrafficExchanges>();
        services.TryAddSingleton<ListDictionaryProposalsUseCase>();

        // The example editor's validation (E5.5).
        services.TryAddSingleton<ValidateEditedValueUseCase>();
    }

    /// <summary>The claims of the team spaces on the APIs without owner (A4.4, A4.5). A validation is scoped: it publishes the assignment through the scoped publisher.</summary>
    private static void AddApiClaims(IServiceCollection services)
    {
        services.TryAddSingleton<IApiClaimSources>(provider => new ApiClaimSources(provider.GetRequiredService<IPersonAtTheWebPage>(),
            provider.GetRequiredService<IKnownTeamSpaces>(), provider.GetRequiredService<IApiProvenances>(), provider.GetRequiredService<IAssignableApis>()));
        services.TryAddSingleton(provider => new ClaimApiUseCase(
            provider.GetRequiredService<IApiClaimJournalGateway>(), provider.GetRequiredService<IApiClaimSources>(), provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new WithdrawApiClaimUseCase(
            provider.GetRequiredService<IApiClaimJournalGateway>(), provider.GetRequiredService<IApiClaimSources>(), provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new RefuseApiClaimUseCase(
            provider.GetRequiredService<IApiClaimJournalGateway>(), provider.GetRequiredService<IApiClaimSources>(), provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddScoped(provider => new ValidateApiClaimUseCase(
            provider.GetRequiredService<IApiClaimJournalGateway>(), provider.GetRequiredService<IApiClaimSources>(), provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetRequiredService<IUserAuthorization>(), provider.GetRequiredService<IDomainEventPublisher>()));
        services.TryAddSingleton<ListApiClaimsUseCase>();
        services.TryAddSingleton<RetrieveApiClaimUseCase>();
        services.TryAddSingleton<ListClosedApiClaimsUseCase>();
        AddOtherTeamValidation(services);
    }

    /// <summary>The claims a person of another team validates, and the option of the administrators that lets them (A4.6, A4.7).</summary>
    private static void AddOtherTeamValidation(IServiceCollection services)
    {
        services.TryAddSingleton<IOtherTeamValidationJournalGateway>(provider => new OtherTeamValidationJournal(provider.GetRequiredService<IOtherTeamValidationLines>()));
        services.TryAddSingleton<IKeptOtherTeamValidationGateway>(provider => provider.GetRequiredService<IOtherTeamValidationJournalGateway>());
        services.TryAddSingleton<IOtherTeamClaimSources>(provider => new OtherTeamClaimSources(
            provider.GetRequiredService<IApiClaimSources>(), provider.GetRequiredService<IKeptOtherTeamValidationGateway>(), provider.GetRequiredService<IRecognisedSpaces>(),
            provider.GetRequiredService<IInstanceBindings>(), provider.GetRequiredService<IRightsReadAgain>(), provider.GetRequiredService<IReadersOnceOwned>()));
        services.TryAddSingleton<ListOtherTeamClaimsUseCase>();
        services.TryAddScoped(provider => new ValidateOtherTeamClaimUseCase(
            provider.GetRequiredService<IApiClaimJournalGateway>(), provider.GetRequiredService<IOtherTeamClaimSources>(), provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetRequiredService<IUserAuthorization>(), provider.GetRequiredService<IDomainEventPublisher>()));
        services.TryAddSingleton<ReadOtherTeamValidationUseCase>();
        services.TryAddSingleton(provider => new DecideOtherTeamValidationUseCase(
            provider.GetRequiredService<IOtherTeamValidationJournalGateway>(), provider.GetRequiredService<IPersonAtTheWebPage>(), provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetRequiredService<IUserAuthorization>()));
    }

    /// <summary>
    /// The repositories of the team spaces, those the settings bind and those the journal attaches (A2.8), and the APIs assigned to
    /// them (A4.1), behind the ports that ask for them: every module that asks one registers them all, so that no reader sees one origin
    /// alone.
    /// </summary>
    internal static void AddTeamBindings(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(_ => ConfiguredTeamBindings.Of(
            FoundrySettings.Text(configuration, "foundry.github.team-bindings"),
            FoundrySettings.Text(configuration, "foundry.azure-devops.team-bindings")));
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IRepositoryLines>(provider => new DatabaseRepositoryLines(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<IApiClaimLines>(provider => new DatabaseApiClaimLines(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<IOtherTeamValidationLines>(provider => new DatabaseOtherTeamValidationLines(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IRepositoryLines>(_ => new FileRepositoryLines(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IApiClaimLines>(provider => new FileApiClaimLines(StoresModule.DecisionsDirectoryOf(configuration), provider.GetRequiredService<IRepositoryLines>().Assignments));
        services.TryAddSingleton<IOtherTeamValidationLines>(_ => new FileOtherTeamValidationLines(StoresModule.DecisionsDirectoryOf(configuration)));
        services.AddApiDeletions(configuration);
        services.AddSpaceArchives(configuration);
        services.TryAddSingleton<IApiClaimJournalGateway>(provider => new ClaimsWithoutDeletedApis(new ClaimsOfOpenSpaces(
            new ApiClaimJournal(provider.GetRequiredService<IApiClaimLines>(), provider.GetRequiredService<IKeptRepositoriesGateway>()), provider.GetRequiredService<IArchivedSpaces>()),
            provider.GetRequiredService<IDeletedApis>()));
        services.TryAddSingleton<IKeptApiClaimsGateway>(provider => provider.GetRequiredService<IApiClaimJournalGateway>());
        services.TryAddSingleton(provider => new RepositoryJournal(provider.GetRequiredService<IRepositoryLines>(), provider.GetRequiredService<ConfiguredTeamBindings>()));
        // A2.2: what a space archived holds stays noted and gives nothing, whoever asks.
        services.TryAddSingleton(provider => new RepositoriesOfOpenSpaces(provider.GetRequiredService<RepositoryJournal>(), provider.GetRequiredService<IArchivedSpaces>()));
        services.TryAddSingleton<IRepositoryJournalGateway>(provider => provider.GetRequiredService<RepositoriesOfOpenSpaces>());
        services.TryAddSingleton<IKeptRepositoriesGateway>(provider => provider.GetRequiredService<RepositoriesOfOpenSpaces>());
        services.TryAddSingleton<ITeamBindings>(provider => provider.GetRequiredService<RepositoriesOfOpenSpaces>());
        services.TryAddSingleton<IInstanceBindings>(provider => provider.GetRequiredService<RepositoriesOfOpenSpaces>());
        services.TryAddSingleton<ITeamSpaceRepositoryOwners, TeamSpaceRepositoryOwners>();
        services.TryAddSingleton<IAssignmentJournalGateway>(provider => new AssignmentsToOpenSpaces(
            provider.GetRequiredService<RepositoryJournal>().Assignments, provider.GetRequiredService<IArchivedSpaces>()));
        services.TryAddSingleton<IKeptAssignmentsGateway>(provider => provider.GetRequiredService<IAssignmentJournalGateway>());
    }

    internal static IServiceCollection AddTeamFolder(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(_ => new FileSystemTeamFolder(TeamSpacesDirectoryOf(configuration)));
        // EP-003-S07: the subscriptions each team space declares in .foundry/subscriptions.yaml (FR-303).
        services.TryAddSingleton<ITeamSubscriptionFilesGateway>(_ => new FileSystemTeamSubscriptions(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamFolderGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton<ITeamFolderFilesGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton<ITeamTrafficSettingsGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton<ITeamDivergenceSettingsGateway>(_ => new FileSystemTeamDivergenceSettings(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamContractSourcesGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton<ITeamRepositoriesGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton<ITeamAiChoicesGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton<ITeamSetupsGateway>(_ => new FileSystemTeamSetups(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamAuditRulesGateway>(_ => new FileSystemTeamAuditRules(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton(_ => new FileSystemTeamMappings(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamTrafficMappingsGateway>(provider => provider.GetRequiredService<FileSystemTeamMappings>());
        services.TryAddSingleton<ITeamMappingsGateway>(provider => provider.GetRequiredService<FileSystemTeamMappings>());
        services.TryAddSingleton<ITeamLinkFilesGateway>(_ => new FileSystemTeamLinks(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamTransitionFilesGateway>(_ => new FileSystemTeamTransitions(TeamSpacesDirectoryOf(configuration)));
        return services;
    }

    /// <summary>
    /// The directory of the team spaces: <c>foundry.team-spaces.directory</c>, else <c>team-spaces</c>; an empty value is
    /// a missing one, as SmallRye Config reads it.
    /// </summary>
    internal static string TeamSpacesDirectoryOf(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, TeamSpacesDirectory) is { Length: > 0 } directory ? directory : "team-spaces";
}
