using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: the lock Kiota wrote beside a client in the person's repository, <c>kiota-lock.json</c> (FR-405, EP-004-S04 Q4),
/// read and never written; none when the folder of the client holds none.
/// </summary>
public interface IClientLocksGateway
{
    Task<ClientLock?> LockOfAsync(ClientName client, CancellationToken cancellationToken);
}
