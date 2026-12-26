using Foundry.Application.Access.Published;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the trusted pipelines (EP-007, principle 7), read again in their journal on every call. A journal that cannot be read trusts nobody
/// (<see cref="TrustedPipelinesUnreadableException"/>).
/// </summary>
public interface ITrustedPipelinesGateway
{
    /// <summary>The pipelines as the decisions tell them.</summary>
    Task<TrustedPipelines> ReadAsync(CancellationToken cancellationToken);
}
