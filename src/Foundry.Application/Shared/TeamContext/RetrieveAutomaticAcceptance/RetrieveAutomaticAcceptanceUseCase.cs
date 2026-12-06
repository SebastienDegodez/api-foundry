using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Handles <see cref="RetrieveAutomaticAcceptanceQuery"/> from the team space's own <c>config.yaml</c>, read again on
/// every call (§11 Isolation): the threshold as <see cref="RetrieveConfidenceThresholdUseCase"/> reads it, and the keys
/// <c>autoAccept</c> and <c>autoMerge</c>; a file that cannot be read allows nothing.
/// </summary>
public sealed class RetrieveAutomaticAcceptanceUseCase(ITeamFolderFilesGateway files)
{
    public AutomaticAcceptanceSetting Handle(RetrieveAutomaticAcceptanceQuery query)
    {
        ConfidenceThresholdSetting threshold = new RetrieveConfidenceThresholdUseCase(files).Retrieve(query.TeamSpaceId);
        return new AutomaticAcceptanceSetting(threshold,
            Allowed(query, configuration => configuration.AllowsAutomaticAcceptance()),
            Allowed(query, configuration => configuration.AllowsAutomaticMerge()));
    }

    private bool Allowed(RetrieveAutomaticAcceptanceQuery query, Func<ConfigurationText, bool> rule)
    {
        try
        {
            return files.ConfigurationTextOf(query.TeamSpaceId) is { } text && rule(new ConfigurationText(text));
        }
        catch (TeamFolderUnreadableException)
        {
            return false;
        }
    }
}
