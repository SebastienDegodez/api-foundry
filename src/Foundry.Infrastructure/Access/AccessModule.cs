using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Infrastructure.Stores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// Composition of the rights in the team spaces (A2.2): the journal of the roles, beside the decisions of the instance or in the
/// database of its state (<see cref="StateStorageModule"/>), and the use cases an administrator gives and reads them with.
/// </summary>
public static class AccessModule
{
    public static IServiceCollection AddAccessModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        AddJournal(services, configuration);
        services.TryAddSingleton(provider => new DecideSpaceRoleUseCase(
            provider.GetRequiredService<IRoleJournalGateway>(), provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new ListSpaceRolesUseCase(
            provider.GetRequiredService<IKeptRolesGateway>(), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new ListMyTeamSpacesUseCase(provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new ListTeamSpacesUseCase(
            provider.GetRequiredService<IKeptRolesGateway>(), provider.GetRequiredService<IBoundTeamSpaces>(), provider.GetRequiredService<IUserAuthorization>()));
        return services;
    }

    private static void AddJournal(IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton(provider => new DatabaseRoleJournal(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddSingleton<IRoleJournalGateway>(provider => provider.GetRequiredService<DatabaseRoleJournal>());
            services.TryAddSingleton<IKeptRolesGateway>(provider => provider.GetRequiredService<DatabaseRoleJournal>());
            return;
        }

        services.TryAddSingleton(_ => new FileRoleJournal(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IRoleJournalGateway>(provider => provider.GetRequiredService<FileRoleJournal>());
        services.TryAddSingleton<IKeptRolesGateway>(provider => provider.GetRequiredService<FileRoleJournal>());
    }
}
