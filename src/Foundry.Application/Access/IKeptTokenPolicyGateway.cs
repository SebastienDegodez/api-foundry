using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: what the administrators allow the personal tokens of the instance (A6.2), only read. One that cannot be read allows none
/// (<see cref="PersonalTokensUnreadableException"/>): it may have closed them all.
/// </summary>
public interface IKeptTokenPolicyGateway
{
    /// <summary>The policy as the decisions leave it, read again each time, so that a decision holds on every replica from the next call on.</summary>
    Task<TokenPolicies> ReadAsync(CancellationToken cancellationToken);
}
