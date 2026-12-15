using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceAutomaticRules"/>: the team space's own <c>config.yaml</c>, read again on
/// every call (§11 Isolation), as the domain reads it (<see cref="ConfigurationText"/>). A file that cannot be read (an
/// I/O error, text that is not UTF-8, a link out of the team space) gives the default threshold marked not valid and
/// allows nothing (E4.3, E5.3): a review never fails on it. No entry point: Proposal's adapters call it through the
/// interface.
/// </summary>
public sealed class TeamSpaceAutomaticRules(ITeamFolderFilesGateway files) : ITeamSpaceAutomaticRules
{
    public async ValueTask<AutomaticRules> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        try
        {
            if (await files.ConfigurationUnreadableAsync(teamSpaceId, cancellationToken))
            {
                return Unreadable();
            }

            // Stryker disable once String : a text without these lines reads as the empty text does
            var configuration = new ConfigurationText(await files.ConfigurationTextOfAsync(teamSpaceId, cancellationToken) ?? "");
            var threshold = configuration.ThresholdReading();
            return new AutomaticRules(threshold.Threshold.Value, threshold.Valid,
                configuration.AllowsAutomaticAcceptance(), configuration.AllowsAutomaticMerge());
        }
        catch (TeamFolderUnreadableException)
        {
            return Unreadable();
        }
    }

    private static AutomaticRules Unreadable() => new(ConfidenceThresholdReading.NotValid().Threshold.Value, false, false, false);
}
