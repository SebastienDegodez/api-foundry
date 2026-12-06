using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of zone 4 of the Administration screen (§11 Audit): the calls per provider over the period, the latest calls
/// of every team space, newest first, the team spaces whose journal could not be read whole, and whether the journals could
/// be listed at all: when they could not, nothing is counted (Java <c>AiUsage</c>).
/// </summary>
public sealed record AiUsageViewModel(ValueList<ProviderCalls> Providers, ValueList<AiCallEntry> Latest, ValueList<TeamSpaceId> Unreadable, bool Listed)
{
    /// <summary>The usage of journals that could be listed.</summary>
    public AiUsageViewModel(ValueList<ProviderCalls> providers, ValueList<AiCallEntry> latest, ValueList<TeamSpaceId> unreadable)
        : this(providers, latest, unreadable, true)
    {
    }

    /// <summary>The usage of journals that could not be listed: none, and said so.</summary>
    public static AiUsageViewModel Unlisted() => new([], [], [], false);
}
