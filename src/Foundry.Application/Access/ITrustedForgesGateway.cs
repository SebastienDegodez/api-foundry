using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the trusted forges (EP-007, principle 7), read again in their journal on every call. A journal that cannot be read trusts nobody
/// (<see cref="TrustedForgesUnreadableException"/>).
/// </summary>
public interface ITrustedForgesGateway
{
    /// <summary>The organisations as the decisions tell them.</summary>
    Task<TrustedForges> ReadAsync(CancellationToken cancellationToken);
}
