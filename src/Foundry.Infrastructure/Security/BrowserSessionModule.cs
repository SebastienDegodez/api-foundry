using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.Stores;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// What the browser session keeps where every replica reads it. The sessions themselves, an <see cref="IDistributedCache"/>
/// under the key <see cref="Sessions"/>, which the session cookie names, are in the storage of <c>foundry.storage.mode</c>
/// (the database of the instance's state in <c>sqlite</c> and <c>postgresql</c> modes, the folder of
/// <c>foundry.decisions.directory</c> in <c>file</c> mode). The keys that protect them are in the PostgreSQL database
/// (<see cref="SharedKeyRing"/>); outside PostgreSQL, or when it is set, the key comes from the configuration
/// (<see cref="ConfiguredKeyRing"/>), and its absence stops the start.
/// </summary>
public static class BrowserSessionModule
{
    /// <summary>The key of the <see cref="IDistributedCache"/> of the sessions of the browser.</summary>
    public const string Sessions = "foundry.browser-sessions";

    /// <summary>The name every replica protects with: the same keys open the same cookies.</summary>
    private const string ApplicationName = "foundry";

    public static IServiceCollection AddBrowserSessionModule(this IServiceCollection services, IConfiguration configuration)
    {
        var postgresql = StateStorageModule.ModeOf(configuration) == "postgresql";
        var configured = FoundrySettings.Text(configuration, ConfiguredKeyRing.Setting) is { Length: > 0 } file || !postgresql
            ? ConfiguredKeyRing.Read(FoundrySettings.Text(configuration, ConfiguredKeyRing.Setting))
            : null;
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddKeyedSingleton<IDistributedCache>(Sessions, (provider, _) =>
                new DatabaseBrowserSessions(provider.GetRequiredService<IStateDatabase>(), provider.GetService<TimeProvider>() ?? TimeProvider.System));
        }

        services.TryAddKeyedSingleton<IDistributedCache>(Sessions, (provider, _) =>
            new FileBrowserSessions(StoresModule.DecisionsDirectoryOf(configuration), provider.GetService<TimeProvider>() ?? TimeProvider.System));
        services.AddDataProtection().SetApplicationName(ApplicationName);
        if (configured is not null)
        {
            // The key comes from the configuration, the same for every replica: none is generated nor written.
            services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(new ConfigureOptions<KeyManagementOptions>(options =>
            {
                options.XmlRepository = configured;
                options.AutoGenerateKeys = false;
            }));
            return services;
        }

        // PostgreSQL: the keys live in the database every replica shares.
        services.TryAddSingleton<IBrowserSessionKeyStore>(provider => new DatabaseBrowserSessionKeys(provider.GetRequiredService<IStateDatabase>()));
        services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(provider => new ConfigureOptions<KeyManagementOptions>(options =>
            options.XmlRepository = new SharedKeyRing(provider.GetRequiredService<IBrowserSessionKeyStore>())));
        return services;
    }
}
