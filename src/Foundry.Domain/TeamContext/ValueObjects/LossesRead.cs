using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The partner accesses a person read they were about to end, and confirmed (A4.2), as <see cref="LostPartnerAccess.Keys"/> writes them:
/// one that came since is not among them, so the confirmation is asked again.
/// </summary>
public sealed record LossesRead(IReadOnlyCollection<string> Keys)
{
    /// <summary>Nothing read, nothing confirmed.</summary>
    public static LossesRead None { get; } = new([]);

    /// <summary>Refuses, with <see cref="PartnersLoseAccessException"/> which names them all, as long as one access was not read.</summary>
    public void RequireAll(IReadOnlyList<LostPartnerAccess> lost)
    {
        if (lost.SelectMany(one => one.Keys()).Any(key => !Keys.Contains(key)))
        {
            throw new PartnersLoseAccessException(lost);
        }
    }
}
