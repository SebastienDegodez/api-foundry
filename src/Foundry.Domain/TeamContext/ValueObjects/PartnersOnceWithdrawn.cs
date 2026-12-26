using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The partner companies an API is open to, and what becomes of their access once its assignment is withdrawn: it follows the API to the
/// spaces its repositories tell (A4.3), or, <paramref name="LoseIt"/>, it ends, the API having no owner any more (A4.2).
/// </summary>
public sealed record PartnersOnceWithdrawn(IReadOnlyList<NamedPartner> Partners, bool LoseIt)
{
    /// <summary>
    /// Refuses, with <see cref="PartnersLoseAccessException"/> for a loss and <see cref="ApiOpenToPartnersException"/> otherwise, as long
    /// as the person did not read that very sentence about every company: having read that an access follows the API confirms no loss.
    /// </summary>
    internal void RequireRead(ApiName api, PartnersRead read)
    {
        if (LoseIt)
        {
            read.RequireLosses(api, Partners);
            return;
        }

        read.RequireAll(api, Partners);
    }
}
