using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Ai;

/// <summary>
/// The team spaces an AI provider serves, as an instance setting writes them (E4.5): <c>*</c> for every team space, or
/// team spaces separated by commas (<c>payments-team, claims-team</c>). An empty setting serves no team space.
/// </summary>
internal static class ConfiguredSpaces
{
    private const string Every = "*";

    /// <summary>
    /// The team spaces this setting names; an entry that is not a team space stops the start, naming the setting
    /// (<see cref="ArgumentException"/>).
    /// </summary>
    internal static EnabledSpaces Of(string setting, string? text)
    {
        var written = (text ?? string.Empty).Trim();
        if (written == Every)
        {
            return EnabledSpaces.Every();
        }

        var entries = written.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (entries.FirstOrDefault(entry => !TeamSpaceId.IsTeamSpace(entry)) is { } refused)
        {
            throw new ArgumentException($"{setting} names {refused}, which is not a team space: * or team spaces separated by commas", nameof(setting));
        }

        return EnabledSpaces.Only(entries.Distinct(StringComparer.Ordinal).Select(entry => new TeamSpaceId(entry)));
    }
}
