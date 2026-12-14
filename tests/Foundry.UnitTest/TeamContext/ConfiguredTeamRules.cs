using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The rules Proposal reads from a team space's <c>config.yaml</c> (E4.3, E1.13, E5.3), read again on every question
/// as the domain's <see cref="ConfigurationText"/> reads them; a file that cannot be read allows nothing and gives the
/// default threshold marked not valid. The test double of Proposal's two ports, over the files of a team folder.
/// </summary>
internal sealed class ConfiguredTeamRules(ITeamFolderFilesGateway files) : ITeamAcceptanceRules, IConfidenceThresholds
{
    public async ValueTask<AcceptanceSetting> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        new(await AllowedAsync(teamSpaceId, configuration => configuration.AllowsAutomaticAcceptance(), cancellationToken),
            await ThresholdAsync(teamSpaceId, cancellationToken),
            await AllowedAsync(teamSpaceId, configuration => configuration.AllowsAutomaticMerge(), cancellationToken));

    async ValueTask<ReviewThreshold> IConfidenceThresholds.OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        await ThresholdAsync(teamSpaceId, cancellationToken);

    private async ValueTask<ReviewThreshold> ThresholdAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        try
        {
            if (await files.ConfigurationUnreadableAsync(teamSpaceId, cancellationToken))
            {
                return Of(ConfidenceThresholdReading.NotValid());
            }

            return Of(new ConfigurationText(await files.ConfigurationTextOfAsync(teamSpaceId, cancellationToken) ?? "").ThresholdReading());
        }
        catch (TeamFolderUnreadableException)
        {
            return Of(ConfidenceThresholdReading.NotValid());
        }
    }

    private async ValueTask<bool> AllowedAsync(
        TeamSpaceId teamSpaceId, Func<ConfigurationText, bool> rule, CancellationToken cancellationToken)
    {
        try
        {
            return await files.ConfigurationTextOfAsync(teamSpaceId, cancellationToken) is { } text && rule(new ConfigurationText(text));
        }
        catch (TeamFolderUnreadableException)
        {
            return false;
        }
    }

    private static ReviewThreshold Of(ConfidenceThresholdReading reading) => new(reading.Threshold.Value, reading.Valid);
}
