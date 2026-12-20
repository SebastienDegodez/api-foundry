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
/// What the browser session keeps where every replica reads it, in the storage mode of <c>foundry.storage.mode</c> (the
/// database of the instance's state in <c>sqlite</c> and <c>postgresql</c> modes, the folder of
/// <c>foundry.decisions.directory</c> in <c>file</c> mode): the keys that protect it (<see cref="SharedKeyRing"/>), and the
/// sessions themselves, an <see cref="IDistributedCache"/> under the key <see cref="Sessions"/>, which the session cookie
/// names.
/// </summary>
public static class BrowserSessionModule
{
    /// <summary>The key of the <see cref="IDistributedCache"/> of the sessions of the browser.</summary>
    public const string Sessions = "foundry.browser-sessions";

    /// <summary>The name every replica protects with: the same keys open the same cookies.</summary>
    private const string ApplicationName = "foundry";

    public static IServiceCollection AddBrowserSessionModule(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IBrowserSessionKeyStore>(provider => new DatabaseBrowserSessionKeys(provider.GetRequiredService<IStateDatabase>()));
            services.TryAddKeyedSingleton<IDistributedCache>(Sessions, (provider, _) =>
                new DatabaseBrowserSessions(provider.GetRequiredService<IStateDatabase>(), provider.GetService<TimeProvider>() ?? TimeProvider.System));
        }

        var directory = StoresModule.DecisionsDirectoryOf(configuration);
        services.TryAddSingleton<IBrowserSessionKeyStore>(_ => new FileBrowserSessionKeys(directory));
        services.TryAddKeyedSingleton<IDistributedCache>(Sessions, (provider, _) =>
            new FileBrowserSessions(directory, provider.GetService<TimeProvider>() ?? TimeProvider.System));
        services.AddDataProtection().SetApplicationName(ApplicationName);
        services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(provider => new ConfigureOptions<KeyManagementOptions>(options =>
            options.XmlRepository = new SharedKeyRing(provider.GetRequiredService<IBrowserSessionKeyStore>())));
        return services;
    }
}
