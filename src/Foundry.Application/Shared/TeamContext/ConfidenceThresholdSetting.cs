using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Published record: the confidence threshold of a team space (E4.3, E5.3) and whether its <c>config.yaml</c> writes it as
/// a threshold. A configuration that names none has the default 0.80, valid; one that writes something else
/// (<c>0.955</c>, <c>95%</c>), or cannot be read, has the default 0.80 too, marked not valid, so that nothing is decided
/// automatically on it.
/// </summary>
public sealed record ConfidenceThresholdSetting(ConfidenceThreshold Threshold, bool Valid)
{
    internal static ConfidenceThresholdSetting Written(ConfidenceThreshold threshold) => new(threshold, true);

    internal static ConfidenceThresholdSetting Invalid() => new(ConfidenceThreshold.Unset(), false);
}
