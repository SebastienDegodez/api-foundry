using Foundry.Infrastructure.Stores;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The keys that protect the browser session, kept where every replica reads them (<see cref="SharedKeyRing"/>), in the
/// storage mode of <c>foundry.storage.mode</c>: the database of the instance's state in <c>sqlite</c> and <c>postgresql</c>
/// modes, the folder of <c>foundry.decisions.directory</c> in <c>file</c> mode.
/// </summary>
public static class BrowserSessionKeysModule
{
    /// <summary>The name every replica protects with: the same keys open the same cookies.</summary>
    private const string ApplicationName = "foundry";

    public static IServiceCollection AddBrowserSessionKeysModule(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IBrowserSessionKeyStore>(provider => new DatabaseBrowserSessionKeys(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IBrowserSessionKeyStore>(_ => new FileBrowserSessionKeys(StoresModule.DecisionsDirectoryOf(configuration)));
        services.AddDataProtection().SetApplicationName(ApplicationName);
        services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(provider => new ConfigureOptions<KeyManagementOptions>(options =>
            options.XmlRepository = new SharedKeyRing(provider.GetRequiredService<IBrowserSessionKeyStore>())));
        return services;
    }
}
