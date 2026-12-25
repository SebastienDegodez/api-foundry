using Foundry.Infrastructure.TeamContext;

namespace Foundry.IntegrationTest.Containers;

/// <summary>The repositories of the team spaces when only the settings of the instance bind some: no administrator decided anything.</summary>
internal static class SettingsAlone
{
    internal static RepositoryJournal Of(string? gitHub, string? azureDevOps) =>
        new(new FileRepositoryLines(Path.Combine(Path.GetTempPath(), "foundry-no-decision")), ConfiguredTeamBindings.Of(gitHub, azureDevOps));
}
