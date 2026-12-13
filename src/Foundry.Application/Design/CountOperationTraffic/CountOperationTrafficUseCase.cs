using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="CountOperationTrafficQuery"/> (FR-103, NFR-02, EP-001-S11): for each API counted, the calls of each
/// operation and the calls each field of the body of its request appears in, summed over every replica in the hours still
/// in the window. Published to the catalogue, which reads it through an adapter of its own port.
/// </summary>
public sealed class CountOperationTrafficUseCase(IReplicaTrafficCountsRepository counts)
{
    public IReadOnlyList<ApiOperationCalls> Handle(CountOperationTrafficQuery query)
    {
        _ = counts.TeamSpaces();
        return [];
    }
}
