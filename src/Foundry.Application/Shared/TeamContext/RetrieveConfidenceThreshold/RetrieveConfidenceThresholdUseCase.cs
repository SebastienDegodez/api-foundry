using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Retrieves the confidence threshold of the team space, under which a review item is marked (E4.3, E5.3), from the team
/// space's own <c>config.yaml</c>, read again on every call (§11 Isolation): its key <c>confidenceThreshold</c>, the
/// default 0.80 when the key or the file is absent. A value that is not a threshold, or a file that cannot be read (an I/O
/// error, text that is not UTF-8, a link out of the team space), gives the default marked not valid: the Context screen
/// shows it to be fixed (E5.3) and a review never fails on it.
/// </summary>
public sealed class RetrieveConfidenceThresholdUseCase(ITeamFolderFilesGateway files)
{
    public ConfidenceThresholdSetting Retrieve(TeamSpaceId teamSpaceId)
    {
        try
        {
            RequireReadable(teamSpaceId);
            // Stryker disable once String : a text without a confidenceThreshold line reads Unset, as the empty text does
            var configuration = new ConfigurationText(files.ConfigurationTextOf(teamSpaceId) ?? "");
            return ConfidenceThresholdSetting.Of(configuration.ThresholdReading());
        }
        catch (TeamFolderUnreadableException)
        {
            return ConfidenceThresholdSetting.Of(ConfidenceThresholdReading.NotValid());
        }
    }

    private void RequireReadable(TeamSpaceId teamSpaceId)
    {
        if (files.ConfigurationUnreadable(teamSpaceId))
        {
            throw new TeamFolderUnreadableException();
        }
    }

    public async ValueTask<ConfidenceThresholdSetting> RetrieveAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        try
        {
            if (await files.ConfigurationUnreadableAsync(teamSpaceId, cancellationToken))
            {
                throw new TeamFolderUnreadableException();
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
}
