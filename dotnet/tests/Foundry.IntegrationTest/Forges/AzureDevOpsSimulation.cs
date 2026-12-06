using System.Collections.Concurrent;
using System.Text;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// Azure DevOps simulated by the shared Microcks of the run (PRD §11 Tests): the description of the Azure DevOps REST API
/// Foundry calls, its JS dispatchers and its answers, linked from the Java tests (<c>azure-devops/*.yaml</c>), and the
/// tokens its dispatchers know. Port of the Java <c>AzureDevOpsSimulation</c>.
/// </summary>
internal static class AzureDevOpsSimulation
{
    public const string Service = "Azure DevOps REST API";
    public const string Version = "7.1";

    /// <summary>A personal access token with « Code (Read &amp; Write) ».</summary>
    public const string WriteToken = "foundry-azure-devops-pat";

    /// <summary>A personal access token with « Code (Read) » only: every write and every evaluation of rights is 401.</summary>
    public const string ReadToken = "foundry-azure-devops-read-pat";

    /// <summary>A service principal's bearer token, same rights as <see cref="WriteToken"/>.</summary>
    public const string BearerToken = "foundry-azure-devops-bearer";

    /// <summary>
    /// A personal access token with « Code (Read &amp; Write) » but without the scope of security evaluations: the
    /// evaluation of rights is 401, the writes pass.
    /// </summary>
    public const string CodeToken = "foundry-azure-devops-code-pat";

    /// <summary>A personal access token Azure DevOps no longer accepts: every request gets its sign-in page, 203 in HTML.</summary>
    public const string ExpiredToken = "foundry-azure-devops-expired-pat";

    public static ForgeSimulation Simulation { get; } = new(Service, Version,
        "azure-devops/azure-devops-rest-api.yaml", "azure-devops/azure-devops-metadata.yaml", "azure-devops/azure-devops-examples.yaml");

    private static readonly ConcurrentDictionary<string, string> TokenFiles = new(StringComparer.Ordinal);

    /// <summary>A file holding this token, as a Secret mounted in the pod would; written once per token and run.</summary>
    public static string TokenFile(string token) => TokenFiles.GetOrAdd(token, Write);

    private static string Write(string token)
    {
        var file = Path.Combine(Path.GetTempPath(), "azure-devops-token-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(file, token + "\n", new UTF8Encoding(false));
        return file;
    }
}
