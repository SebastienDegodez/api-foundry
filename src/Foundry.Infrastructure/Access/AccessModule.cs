using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Access.Published;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.Shared;
using Foundry.Application.ClientGeneration.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.SharedKernel.Events;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// Composition of the rights in the team spaces (A2.2): the journals of the roles, of the rights on single APIs and of the team spaces, beside the decisions of the instance or in the
/// database of its state (<see cref="StateStorageModule"/>), and the use cases an administrator gives and reads them with.
/// </summary>
public static class AccessModule
{
    public static IServiceCollection AddAccessModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSpaceArchives(configuration);
        AddJournals(services, configuration);
        services.TryAddSingleton(provider => new DecideSpaceRoleUseCase(
            provider.GetRequiredService<IRoleJournalGateway>(), provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new ListSpaceRolesUseCase(
            provider.GetRequiredService<IKeptRolesGateway>(), provider.GetRequiredService<IUserAuthorization>()));
        AddTeamSpaces(services, configuration);
        AddJoinRequests(services);
        AddTrustedForges(services, configuration);
        AddTrustedPipelines(services, configuration);
        services.TryAddSingleton<ISpaceApis>(provider => new CatalogueSpaceApis(provider.GetRequiredService<ITeamSpaceApis>()));
        services.TryAddSingleton(provider => new DecideApiRightUseCase(
            provider.GetRequiredService<IApiRightJournalGateway>(), provider.GetRequiredService<ISpaceApis>(), provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new ListApiRightsUseCase(
            provider.GetRequiredService<IKeptApiRightsGateway>(), provider.GetRequiredService<ISpaceApis>(), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new ExplainApiRightsUseCase(
            provider.GetRequiredService<IKeptRolesGateway>(), provider.GetRequiredService<IKeptApiRightsGateway>(), provider.GetRequiredService<ISpaceApis>(),
            provider.GetRequiredService<IUserAuthorization>()));
        return services;
    }

    /// <summary>
    /// The personal tokens (A6.1, A6.3), beside the decisions of the instance or in the database of its state. The entry point gives how to find
    /// the current user and when their identity was read, none when it does not come from the web page.
    /// </summary>
    public static IServiceCollection AddPersonalTokensModule(
        this IServiceCollection services, IConfiguration configuration, Func<IServiceProvider, ClaimsPrincipal> currentUser, Func<IServiceProvider, DateTimeOffset?> readAt)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IPersonSignedIn>(provider => new PersonSignedIn(
            () => currentUser(provider), () => readAt(provider), provider.GetRequiredService<IUserAuthorization>(), provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<IPersonAtTheWebPage>(provider => new PersonAtTheWebPage(provider.GetRequiredService<IPersonSignedIn>()));
        services.TryAddSingleton(TokensOf(services, configuration));
        services.TryAddSingleton<ITokenUsesGateway>(TokenUsesOf(services, configuration));
        services.TryAddSingleton<IPersonalTokenRepository>(provider => provider.GetRequiredService<ReadablePersonalTokens>());
        services.TryAddSingleton<IPersonReadingsGateway>(provider => provider.GetRequiredService<ReadablePersonalTokens>());
        services.TryAddSingleton<ICreatedTokens>(provider => provider.GetRequiredService<ReadablePersonalTokens>());
        AddTokenPolicy(services, configuration);
        AddAgents(services, configuration);
        services.TryAddSingleton<CreatePersonalTokenUseCase>();
        services.TryAddSingleton<ListPersonalTokensUseCase>();
        services.TryAddSingleton<ITokenCallsGateway, TokenCallsOfTheMinute>();
        services.TryAddSingleton<CountTokenCallUseCase>();
        services.TryAddSingleton<GiveBackTokenCallUseCase>();
        services.TryAddSingleton<IdentifyTokenBearerUseCase>();
        services.TryAddSingleton<RevokePersonalTokenUseCase>();
        services.TryAddSingleton<IIssuedTokenSources, IssuedTokenSources>();
        services.TryAddSingleton<ListSpaceTokensUseCase>();
        services.TryAddSingleton<ListInstanceTokensUseCase>();
        services.TryAddSingleton<RecordTokenUseUseCase>();
        services.TryAddSingleton<RefreshPersonReadingUseCase>();
        AddRepeatableCalls(services, configuration);
        return services;
    }

    /// <summary>The creations asked with an idempotency key, where every replica finds their first answer.</summary>
    private static void AddRepeatableCalls(IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IRepeatableCallRepository>(provider => new DatabaseRepeatableCalls(provider.GetRequiredService<IStateDatabase>(), provider.GetRequiredService<TimeProvider>()));
        }

        services.TryAddSingleton<IRepeatableCallRepository>(provider => new FileRepeatableCalls(StoresModule.DecisionsDirectoryOf(configuration), provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<ReadFirstAnswerUseCase>();
        services.TryAddSingleton<StartRepeatableCallUseCase>();
        services.TryAddSingleton<EndRepeatableCallUseCase>();
    }

    /// <summary>What the instance allows its personal tokens (A6.2): decided, read by the administrators, and asked at each call.</summary>
    private static void AddTokenPolicy(IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<ITokenPolicyLines>(provider => new DatabaseTokenPolicyLines(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<ITokenPolicyLines>(_ => new FileTokenPolicyLines(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<ITokenPolicyJournalGateway>(provider => new TokenPolicyJournal(provider.GetRequiredService<ITokenPolicyLines>()));
        services.TryAddSingleton<IKeptTokenPolicyGateway>(provider => provider.GetRequiredService<ITokenPolicyJournalGateway>());
        services.TryAddSingleton<DecideTokenPolicyUseCase>();
        services.TryAddSingleton<ReadTokenPolicyUseCase>();
    }

    /// <summary>The agents the people connect (A6.5): they present themselves, wait for their person, and are asked what they may do at each call.</summary>
    private static void AddAgents(IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IAgentLines>(provider => new DatabaseAgentLines(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<IAgentCallLines>(provider => new DatabaseAgentCallLines(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IAgentCallLines>(_ => new FileAgentCallLines(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IAgentHistoryGateway>(provider => new AgentHistoryStore(provider.GetRequiredService<IAgentCallLines>()));
        services.TryAddSingleton<IKeptAgentHistoryGateway>(provider => provider.GetRequiredService<IAgentHistoryGateway>());
        services.TryAddSingleton<RecordAgentCallUseCase>();
        services.TryAddSingleton<ForgetAgentCallsUseCase>();
        services.TryAddSingleton<ReadAgentHistoryUseCase>();
        services.TryAddSingleton<IAgentLines>(_ => new FileAgentLines(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IAgentConnectionJournalGateway>(provider => new AgentJournal(provider.GetRequiredService<IAgentLines>()));
        services.TryAddSingleton<IKeptAgentConnectionsGateway>(provider => provider.GetRequiredService<IAgentConnectionJournalGateway>());
        services.TryAddSingleton<IAgentUsesGateway>(AgentUsesOf(services, configuration));
        services.TryAddSingleton<PresentAgentUseCase>();
        services.TryAddSingleton<IdentifyAgentUseCase>();
        services.TryAddSingleton<ListWaitingAgentsUseCase>();
        services.TryAddSingleton<ConnectAgentUseCase>();
        services.TryAddSingleton<RefuseAgentUseCase>();
        services.TryAddSingleton<ListMyAgentsUseCase>();
        services.TryAddSingleton<ListInstanceAgentsUseCase>();
        services.TryAddSingleton<ChangeAgentRightsUseCase>();
        services.TryAddSingleton<GiveAgentAdministrationUseCase>();
        services.TryAddSingleton<WithdrawAgentAdministrationUseCase>();
        services.TryAddSingleton<DisconnectAgentUseCase>();
        services.TryAddSingleton<RecordAgentUseUseCase>();
    }

    private static Func<IServiceProvider, AgentUses> AgentUsesOf(IServiceCollection services, IConfiguration configuration)
    {
        const string Whose = "an agent";
        if (services.TryAddDatabaseOfState(configuration))
        {
            return provider => new AgentUses(new RememberedTokenUses(new DatabaseAgentUses(provider.GetRequiredService<IStateDatabase>()), whose: Whose));
        }

        return _ => new AgentUses(new RememberedTokenUses(new FileTokenUses(StoresModule.DecisionsDirectoryOf(configuration), "agent-uses"), whose: Whose));
    }

    private static Func<IServiceProvider, ReadablePersonalTokens> TokensOf(IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            return provider => new ReadablePersonalTokens(
                new DatabasePersonalTokens(provider.GetRequiredService<IStateDatabase>()), new DatabasePersonReadings(provider.GetRequiredService<IStateDatabase>()));
        }

        var directory = StoresModule.DecisionsDirectoryOf(configuration);
        return _ => new ReadablePersonalTokens(new FilePersonalTokens(directory), new FilePersonReadings(directory));
    }

    private static Func<IServiceProvider, RememberedTokenUses> TokenUsesOf(IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            return provider => new RememberedTokenUses(new DatabaseTokenUses(provider.GetRequiredService<IStateDatabase>()));
        }

        return _ => new RememberedTokenUses(new FileTokenUses(StoresModule.DecisionsDirectoryOf(configuration)));
    }

    /// <summary>The team spaces themselves: created, renamed and listed.</summary>
    private static void AddTeamSpaces(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IExistingSpaces>(provider => new ExistingSpaces(
            provider.GetRequiredService<IKeptRolesGateway>(), provider.GetRequiredService<IKeptApiRightsGateway>(), provider.GetRequiredService<IDeclaredTeamSpaces>(),
            provider.GetRequiredService<IStateSpaces>(), InstanceAdministrators.Of(configuration).Group,
            reason => Console.Error.WriteLine("team spaces of a source not listed: " + reason)));
        services.AddGivenSpaceNames(configuration);
        services.TryAddSingleton<IKnownTeamSpaces>(provider => new KnownTeamSpaces(
            provider.GetRequiredService<IKeptSpacesGateway>(), provider.GetRequiredService<IExistingSpaces>(), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton<IRecognisedSpaces>(provider => new RecognisedSpaces(provider.GetRequiredService<IKeptSpacesGateway>(), provider.GetRequiredService<IKeptRolesGateway>()));
        services.TryAddSingleton<CreateTeamSpaceUseCase>();
        services.TryAddSingleton<RenameTeamSpaceUseCase>();
        services.TryAddSingleton<CheckSpaceKnownUseCase>();
        services.TryAddSingleton<ListMyTeamSpacesUseCase>();
        services.TryAddSingleton<ListTeamSpacesUseCase>();
        services.TryAddSingleton<ArchiveTeamSpaceUseCase>();
        services.TryAddSingleton<RestoreTeamSpaceUseCase>();
        services.TryAddSingleton<ListArchivedSpacesUseCase>();
    }

    /// <summary>The requests to join the team spaces (A2.10, A2.11), beside the roles that close them.</summary>
    private static void AddJoinRequests(IServiceCollection services)
    {
        services.TryAddSingleton<IJoinableSpaces>(provider => new SpacesToJoin(provider.GetRequiredService<IKeptSpacesGateway>(), provider.GetRequiredService<IExistingSpaces>()));
        services.TryAddSingleton<IJoinRequestJournalGateway>(provider => new JoinRequestsOfOpenSpaces(
            new JoinRequestJournal(provider.GetRequiredService<IJoinRequestLines>()), provider.GetRequiredService<IArchivedSpaces>()));
        services.TryAddSingleton<AskToJoinUseCase>();
        services.TryAddSingleton<WithdrawJoinRequestUseCase>();
        services.TryAddSingleton<AcceptJoinRequestUseCase>();
        services.TryAddSingleton<RefuseJoinRequestUseCase>();
        services.TryAddSingleton<ListJoinableSpacesUseCase>();
        services.TryAddSingleton<ListJoinRequestsUseCase>();
    }

    /// <summary>The organisations of Azure DevOps whose pipelines Foundry trusts (EP-007): declared, withdrawn and listed.</summary>
    private static void AddTrustedForges(IServiceCollection services, IConfiguration configuration)
    {
        services.AddForgesModule(configuration);
        services.TryAddSingleton<IForgeTrustJournalGateway>(provider => new ForgeTrustJournal(provider.GetRequiredService<IForgeTrustLines>()));
        services.TryAddSingleton<ITrustedForgesGateway>(provider => provider.GetRequiredService<IForgeTrustJournalGateway>());
        services.TryAddSingleton<DeclareForgeOrganisationUseCase>();
        services.TryAddSingleton<WithdrawForgeOrganisationUseCase>();
        services.TryAddSingleton<ListTrustedForgesUseCase>();
        services.TryAddSingleton<IdentifyPipelineIssuerUseCase>();
    }

    /// <summary>
    /// The pipelines trusted with the contract of an API (EP-007): authorised, revoked, listed, and the contract they read. The registrations that read
    /// the catalogue, the repositories of the teams and the SDK repositories come from their own modules.
    /// </summary>
    private static void AddTrustedPipelines(IServiceCollection services, IConfiguration configuration)
    {
        services.AddRevokedSdkPipelines(configuration);
        services.TryAddSingleton<IPipelineSources>(provider => new PipelineSources(
            provider.GetRequiredService<ITeamSpaceApis>(), provider.GetRequiredService<ITeamSpaceRepositoryOwners>(),
            provider.GetRequiredService<IGivenSdkRepositories>(), provider.GetRequiredService<IPipelineRepositories>()));
        services.TryAddSingleton<IPipelineContracts>(provider => new CataloguePipelineContracts(provider.GetRequiredService<IOwnedContracts>()));
        services.TryAddSingleton<AuthorisePipelineUseCase>();
        services.TryAddSingleton<RevokePipelineUseCase>();
        services.TryAddSingleton<ListTrustedPipelinesUseCase>();
        services.TryAddSingleton<ReadApiPipelinesUseCase>();
        services.TryAddSingleton<ReadPipelineContractUseCase>();
    }

    /// <summary>Which pipelines of SDK repositories were revoked, with the journal it is read from: every module that serves or starts them registers it.</summary>
    internal static void AddRevokedSdkPipelines(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IPipelineTrustLines>(provider => new DatabasePipelineTrustLines(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IPipelineTrustLines>(_ => new FilePipelineTrustLines(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IPipelineTrustJournalGateway>(provider => new PipelineTrustJournal(provider.GetRequiredService<IPipelineTrustLines>()));
        // A2.9: read without the APIs deleted now. The revocations of the SDK repositories are read whole: none is ever forgotten.
        services.AddApiDeletions(configuration);
        services.TryAddSingleton<ITrustedPipelinesGateway>(provider => new PipelinesWithoutDeletedApis(
            provider.GetRequiredService<IPipelineTrustJournalGateway>(), provider.GetRequiredService<IDeletedApis>()));
        services.TryAddSingleton<IRevokedSdkPipelines>(provider => new RevokedSdkPipelines(provider.GetRequiredService<IPipelineTrustJournalGateway>()));
    }

    /// <summary>The names given to the team spaces, with the journal they are read from: every module that withholds them registers them.</summary>
    internal static void AddGivenSpaceNames(this IServiceCollection services, IConfiguration configuration)
    {
        AddSpaceJournal(services, configuration);
        services.TryAddSingleton<IKeptSpacesGateway>(provider => provider.GetRequiredService<ISpaceJournalGateway>());
        services.TryAddSingleton<IGivenSpaceNames>(provider => new GivenSpaceNames(provider.GetRequiredService<IKeptSpacesGateway>()));
    }

    /// <summary>
    /// The one rule « is this team space archived » (A2.2), with the journal it is read from: every module that reads the spaces, or what they
    /// hold, registers it.
    /// </summary>
    internal static void AddSpaceArchives(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<ISpaceArchiveLines>(provider => new DatabaseSpaceArchiveLines(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<ISpaceArchiveLines>(_ => new FileSpaceArchiveLines(
            StoresModule.DecisionsDirectoryOf(configuration), new FileAssignmentLines(StoresModule.DecisionsDirectoryOf(configuration))));
        services.TryAddSingleton(provider => new SpaceArchiveJournal(provider.GetRequiredService<ISpaceArchiveLines>()));
        services.TryAddSingleton<ISpaceArchiveJournalGateway>(provider => provider.GetRequiredService<SpaceArchiveJournal>());
        services.TryAddSingleton<IKeptSpaceArchivesGateway>(provider => provider.GetRequiredService<SpaceArchiveJournal>());
        services.TryAddSingleton<IArchivedSpaces>(provider => provider.GetRequiredService<SpaceArchiveJournal>());
    }

    private static void AddSpaceJournal(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSpaceArchives(configuration);
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<ISpaceJournalGateway>(provider => new SpacesNotArchived(
                new DatabaseSpaceJournal(provider.GetRequiredService<IStateDatabase>()), provider.GetRequiredService<IArchivedSpaces>()));
        }

        services.TryAddSingleton<ISpaceJournalGateway>(provider => new SpacesNotArchived(
            new FileSpaceJournal(StoresModule.DecisionsDirectoryOf(configuration)), provider.GetRequiredService<IArchivedSpaces>()));
    }

    private static void AddJournals(IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton(provider => new DatabaseRoleJournal(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<IRoleJournalGateway>(provider => new RolesOfOpenSpaces(provider.GetRequiredService<DatabaseRoleJournal>(), provider.GetRequiredService<IArchivedSpaces>()));
            services.TryAddSingleton<IKeptRolesGateway>(provider => provider.GetRequiredService<DatabaseRoleJournal>());
            services.TryAddSingleton(provider => new DatabaseApiRightJournal(provider.GetRequiredService<IStateDatabase>()));
            AddApiRights<DatabaseApiRightJournal>(services);
            services.TryAddSingleton<IJoinRequestLines>(provider => new DatabaseJoinRequestLines(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<IForgeTrustLines>(provider => new DatabaseForgeTrustLines(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<IStateSpaces>(provider => new DatabaseStateSpaces(provider.GetRequiredService<IStateDatabase>()));
            return;
        }

        services.TryAddSingleton(_ => new FileRoleJournal(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IRoleJournalGateway>(provider => new RolesOfOpenSpaces(provider.GetRequiredService<FileRoleJournal>(), provider.GetRequiredService<IArchivedSpaces>()));
        services.TryAddSingleton<IKeptRolesGateway>(provider => provider.GetRequiredService<FileRoleJournal>());
        services.TryAddSingleton(_ => new FileApiRightJournal(StoresModule.DecisionsDirectoryOf(configuration)));
        AddApiRights<FileApiRightJournal>(services);
        services.TryAddSingleton<IJoinRequestLines>(provider => new FileJoinRequestLines(StoresModule.DecisionsDirectoryOf(configuration), provider.GetRequiredService<FileRoleJournal>()));
        services.TryAddSingleton<IForgeTrustLines>(_ => new FileForgeTrustLines(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IStateSpaces>(_ => new FileStateSpaces(StoresModule.DecisionsDirectoryOf(configuration)));
    }

    /// <summary>
    /// The rights on single APIs kept in this journal: a person decides none in a space archived (A2.2), while an API assigned to another space,
    /// or withdrawn from it, takes with it those given on it alone, wherever they are (A4.1).
    /// </summary>
    private static void AddApiRights<TJournal>(IServiceCollection services) where TJournal : class, IApiRightJournalGateway, IKeptApiRightsGateway
    {
        services.TryAddSingleton<IApiRightJournalGateway>(provider => new ApiRightsOfOpenSpaces(provider.GetRequiredService<TJournal>(), provider.GetRequiredService<IArchivedSpaces>()));
        services.TryAddSingleton<IKeptApiRightsGateway>(provider => provider.GetRequiredService<TJournal>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IDomainEventHandler<ApiAssignmentDecided>, WithdrawReassignedApiRightsHandler>(provider =>
            new WithdrawReassignedApiRightsHandler(provider.GetRequiredService<IKeptApiRightsGateway>(), provider.GetRequiredService<TJournal>(), provider.GetRequiredService<ISpaceApis>())));
    }
}
