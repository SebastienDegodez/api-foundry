namespace Foundry.IntegrationTest.Cli;

/// <summary>Karim's team space of the CLI tests (<c>team-spaces/payments-team</c> of tests/Resources, linked): its <c>.foundry/config.yaml</c> holds the seed 4211 and the pull request language
/// <c>fr</c>.</summary>
internal static class TeamSpaces
{
    public const string SummaryFrench = "6/6 opérations avec un nominal, 4/6 avec une erreur";

    public const string SummaryEnglish = "6/6 operations with a nominal, 4/6 with an error";

    /// <summary>Copies Karim's team space under this directory, in a folder named after the team space.</summary>
    public static string Karim(string directory)
    {
        var teamSpace = Path.Combine(directory, "payments-team");
        Directory.CreateDirectory(Path.Combine(teamSpace, ".foundry"));
        File.Copy(Path.Combine(CliRun.Workspace, "team-spaces", "payments-team", ".foundry", "config.yaml"), Path.Combine(teamSpace, ".foundry", "config.yaml"));
        return teamSpace;
    }

    /// <summary>The contract of a reference dataset, as tests/Resources names it.</summary>
    public static string Contract(string dataset) => Path.Combine(CliRun.Workspace, "reference", dataset, "openapi.yaml");
}
