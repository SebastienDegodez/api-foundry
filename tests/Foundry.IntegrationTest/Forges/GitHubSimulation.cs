namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// GitHub simulated by the shared Microcks of the run (PRD §11 Tests): GitHub's official description, its JS dispatchers and
/// its answers, linked from tests/Resources (<c>github/*.yaml</c>), imported once for every class that reaches it.
/// </summary>
internal static class GitHubSimulation
{
    /// <summary>The service name and version of GitHub's official description.</summary>
    public const string Service = "GitHub v3 REST API";
    public const string Version = "1.1.4";

    /// <summary>The id of the GitHub App the simulation knows.</summary>
    public const string AppId = "123456";

    public static ForgeSimulation Simulation { get; } = new(Service, Version,
        "github/api.github.com.2022-11-28.yaml", "github/github-metadata.yaml", "github/github-examples.yaml");
}
