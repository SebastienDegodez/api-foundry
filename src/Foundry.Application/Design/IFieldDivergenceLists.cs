using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the field divergences a team space lists (E2.9, E2.10, E2.11), read from its traffic and its contracts. Synchronous
/// while its callers are: the adapter reads them in the same thread. Its adapter only reads and delegates to
/// <see cref="FieldDivergenceLists"/>.
/// </summary>
public interface IFieldDivergenceLists
{
    FieldDivergenceListViewModel Listed(TeamSpaceId teamSpaceId);
}
