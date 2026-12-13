using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (E2.17): the hosts the contracts of a team space are served at, with the query
/// parameters they declare as API keys, and the sources that did not answer, as plain records. Synchronous while the
/// downstream port it serves is. Implemented by <see cref="ServedHostsOfDesign"/>.
/// </summary>
public interface IDesignServedHosts
{
    PublishedServedHosts ServedHostsOf(TeamSpaceId teamSpaceId);
}
