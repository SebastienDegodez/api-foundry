using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The operations a notice names, each with the services that call it, first-class collection (FR-303).</summary>
public sealed class NoticedOperations : IEnumerable<NoticedOperation>
{
    private readonly IReadOnlyList<NoticedOperation> operations;

    private NoticedOperations(IEnumerable<NoticedOperation> operations)
    {
        this.operations = [.. operations];
    }

    public static NoticedOperations Of(IEnumerable<NoticedOperation> operations) => new(operations);

    /// <summary>These operations, each with the team spaces of these subscriptions to this API that cover it (FR-303).</summary>
    public NoticedOperations SubscribedBy(ApiSubscriptions subscriptions, ApiName api) =>
        new(operations.Select(operation => operation.SubscribedBy(subscriptions, api)));

    /// <summary>Whether it names no operation.</summary>
    public bool IsEmpty() => operations.Count == 0;

    /// <summary>The team spaces that declare a service calling one of these operations, or that are subscribed to one, each once.</summary>
    public IEnumerable<TeamSpaceId> TeamsToNotify(ServiceTeams teams) => operations.SelectMany(operation => operation.TeamsToNotify(teams)).Distinct();

    /// <summary>
    /// These operations as this team space is told of them: each with the services of that team only, an operation none of
    /// its services calls left out.
    /// </summary>
    public NoticedOperations ForTeam(TeamSpaceId team, ServiceTeams teams) =>
        new(operations.Select(operation => operation.ForTeam(team, teams)).Where(operation => operation.IsCalled()));

    /// <summary>Whether both name the same operations, whatever their services (Q4).</summary>
    public bool NameTheSameAs(NoticedOperations other) => Keys().SetEquals(other.Keys());

    private HashSet<OperationKey> Keys() => [.. operations.Select(operation => operation.Key())];

    public IEnumerator<NoticedOperation> GetEnumerator() => operations.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
