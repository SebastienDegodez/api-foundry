using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An operation a proposed version breaks, and who it is noticed to: the services of the team noticed that call it, and the
/// team spaces subscribed to it by declaration (FR-303). Names only.
/// </summary>
public sealed record NoticedOperation(OperationName Operation, NoticedConsumers Consumers)
{
    /// <summary>An operation called by these services, no team subscribed.</summary>
    public NoticedOperation(OperationName operation, CallingServices services)
        : this(operation, new NoticedConsumers(services, []))
    {
    }

    /// <summary>The services that call it.</summary>
    public CallingServices Services => Consumers.Services;

    /// <summary>The team spaces subscribed to it, by its API or by itself.</summary>
    public IReadOnlyList<TeamSpaceId> Subscribers => Consumers.Subscribers;

    /// <summary>Its verb and path, as <c>diff.classifier v1</c> names it.</summary>
    public OperationKey Key() => Operation.Key;

    /// <summary>Whether a service calls it, or a team is subscribed to it.</summary>
    public bool IsCalled() => !Consumers.IsEmpty();

    /// <summary>Whether its team is told of it by subscription only: none of its services is seen calling it (the traffic first).</summary>
    public bool IsSubscribedOnly() => Consumers.IsSubscribedOnly();

    /// <summary>The team spaces that declare one of the services that call it (Q1), and those subscribed to it.</summary>
    public IEnumerable<TeamSpaceId> TeamsToNotify(ServiceTeams teams) => Consumers.TeamsToNotify(teams);

    /// <summary>The same operation, with the team spaces of these subscriptions that cover it.</summary>
    public NoticedOperation SubscribedBy(ApiSubscriptions subscriptions, ApiName api) =>
        this with { Consumers = Consumers with { Subscribers = subscriptions.TeamsCovering(api, Operation) } };

    /// <summary>The same operation, with only the services this team space declares, and this team space alone when it is subscribed.</summary>
    public NoticedOperation ForTeam(TeamSpaceId team, ServiceTeams teams) => this with { Consumers = Consumers.ForTeam(team, teams) };
}
