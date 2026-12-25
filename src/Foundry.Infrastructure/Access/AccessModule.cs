using Foundry.Application.Access;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.Stores;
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
        AddJournals(services, configuration);
        services.TryAddSingleton(provider => new DecideSpaceRoleUseCase(
            provider.GetRequiredService<IRoleJournalGateway>(), provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new ListSpaceRolesUseCase(
            provider.GetRequiredService<IKeptRolesGateway>(), provider.GetRequiredService<IUserAuthorization>()));
        AddTeamSpaces(services, configuration);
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

    /// <summary>The team spaces themselves: created, renamed and listed.</summary>
    private static void AddTeamSpaces(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IExistingSpaces>(provider => new ExistingSpaces(
            provider.GetRequiredService<IKeptRolesGateway>(), provider.GetRequiredService<IKeptApiRightsGateway>(), provider.GetRequiredService<IDeclaredTeamSpaces>(),
            provider.GetRequiredService<IStateSpaces>(), UserAuthorizationModule.AdministratorsGroupOf(configuration),
            reason => Console.Error.WriteLine("team spaces of a source not listed: " + reason)));
        services.TryAddSingleton<IKeptSpacesGateway>(provider => provider.GetRequiredService<ISpaceJournalGateway>());
        services.TryAddSingleton<CreateTeamSpaceUseCase>();
        services.TryAddSingleton<RenameTeamSpaceUseCase>();
        services.TryAddSingleton<ListMyTeamSpacesUseCase>();
        services.TryAddSingleton<ListTeamSpacesUseCase>();
    }

    private static void AddJournals(IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton(provider => new DatabaseRoleJournal(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<IRoleJournalGateway>(provider => provider.GetRequiredService<DatabaseRoleJournal>());
            services.TryAddSingleton<IKeptRolesGateway>(provider => provider.GetRequiredService<DatabaseRoleJournal>());
            services.TryAddSingleton(provider => new DatabaseApiRightJournal(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<IApiRightJournalGateway>(provider => provider.GetRequiredService<DatabaseApiRightJournal>());
            services.TryAddSingleton<IKeptApiRightsGateway>(provider => provider.GetRequiredService<DatabaseApiRightJournal>());
            services.TryAddSingleton<ISpaceJournalGateway>(provider => new DatabaseSpaceJournal(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<IStateSpaces>(provider => new DatabaseStateSpaces(provider.GetRequiredService<IStateDatabase>()));
            return;
        }

        services.TryAddSingleton(_ => new FileRoleJournal(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IRoleJournalGateway>(provider => provider.GetRequiredService<FileRoleJournal>());
        services.TryAddSingleton<IKeptRolesGateway>(provider => provider.GetRequiredService<FileRoleJournal>());
        services.TryAddSingleton(_ => new FileApiRightJournal(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IApiRightJournalGateway>(provider => provider.GetRequiredService<FileApiRightJournal>());
        services.TryAddSingleton<IKeptApiRightsGateway>(provider => provider.GetRequiredService<FileApiRightJournal>());
        services.TryAddSingleton<ISpaceJournalGateway>(_ => new FileSpaceJournal(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IStateSpaces>(_ => new FileStateSpaces(StoresModule.DecisionsDirectoryOf(configuration)));
    }
}
