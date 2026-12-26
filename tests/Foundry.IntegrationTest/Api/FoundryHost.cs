using Foundry.Api.Security;
using Foundry.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The Api host in process, its OTLP receiver on ports the system picks, so that no test run depends on 4317 and 4318
/// being free; OIDC off and the caller given by <see cref="TestIdentity"/>, the test settings
/// (the test team folders, the test token file, the preproduction OTLP endpoint).
/// </summary>
public class FoundryHost : WebApplicationFactory<Program>
{
    /// <summary>The groups of the caller when a request names none; none, an anonymous caller.</summary>
    protected virtual string? Groups => null;

    /// <summary>The settings a host of a test adds or overrides, as <c>key=value</c> settings.</summary>
    protected virtual IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>();

    /// <summary>The proposals of this host, on disk as in production, in a folder of its own.</summary>
    private readonly string decisions = Path.Combine(Path.GetTempPath(), "foundry-decisions-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseSetting("foundry:otlp:http:port", "0");
        builder.UseSetting("foundry:otlp:grpc:port", "0");
        builder.UseSetting("foundry:otlp:endpoint", "https://foundry.preprod.local:4318");
        builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
        builder.UseSetting("foundry:decisions:directory", decisions);
        builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
        foreach (var (name, value) in Settings)
        {
            builder.UseSetting(name.Replace('.', ':'), value);
        }

        builder.ConfigureTestServices(services => services
            .AddAuthentication(TestIdentity.Name)
            .AddScheme<TestIdentityOptions, TestIdentity>(TestIdentity.Name, options =>
            {
                options.Groups = Groups;
                // A personal token goes to its own scheme, as the default scheme of the entry point sends it (FoundrySecurity).
                options.ForwardDefaultSelector = context => PersonalTokenHandler.IsClaimedBy(context.Request) ? UserAuthorizationModule.PersonalTokens : null;
            }));
        builder.ConfigureTestServices(services => services.Configure<AuthenticationOptions>(options =>
        {
            options.DefaultScheme = TestIdentity.Name;
            options.DefaultChallengeScheme = TestIdentity.Name;
        }));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(decisions))
        {
            Directory.Delete(decisions, recursive: true);
        }
    }
}
