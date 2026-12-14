using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Handles <see cref="RetrieveAutomaticAcceptanceQuery"/> from the team space's own <c>config.yaml</c>, read again on
/// every call (§11 Isolation): the threshold as the domain reads it (<see cref="ConfigurationText.ThresholdReading"/>), and the
/// keys <c>autoAccept</c> and <c>autoMerge</c>; a file that cannot be read allows nothing.
/// </summary>
public sealed class RetrieveAutomaticAcceptanceUseCase(ITeamFolderFilesGateway files)
{
    public async ValueTask<AutomaticAcceptanceSetting> HandleAsync(RetrieveAutomaticAcceptanceQuery query, CancellationToken cancellationToken)
    {
        return new AutomaticAcceptanceSetting(await ThresholdAsync(query.TeamSpaceId, cancellationToken),
            await AllowedAsync(query, configuration => configuration.AllowsAutomaticAcceptance(), cancellationToken),
            await AllowedAsync(query, configuration => configuration.AllowsAutomaticMerge(), cancellationToken));
    }

    private async ValueTask<ConfidenceThresholdSetting> ThresholdAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        try
        {
            if (await files.ConfigurationUnreadableAsync(teamSpaceId, cancellationToken))
            {
                return ConfidenceThresholdSetting.Of(ConfidenceThresholdReading.NotValid());
            }

            // Stryker disable once String : a text without a confidenceThreshold line reads Unset, as the empty text does
            var configuration = new ConfigurationText(await files.ConfigurationTextOfAsync(teamSpaceId, cancellationToken) ?? "");
            return ConfidenceThresholdSetting.Of(configuration.ThresholdReading());
        }
        catch (TeamFolderUnreadableException)
        {
            return ConfidenceThresholdSetting.Of(ConfidenceThresholdReading.NotValid());
        }
    }

    private async ValueTask<bool> AllowedAsync(
        RetrieveAutomaticAcceptanceQuery query, Func<ConfigurationText, bool> rule, CancellationToken cancellationToken)
    {
        try
        {
            return await files.ConfigurationTextOfAsync(query.TeamSpaceId, cancellationToken) is { } text && rule(new ConfigurationText(text));
        }
        catch (TeamFolderUnreadableException)
        {
            return false;
        }
    }
}
