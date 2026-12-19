using System.Collections;

namespace Foundry.Domain.TeamContext;

/// <summary>The subscriptions one team space declares, in the order they were declared, first-class collection (FR-303).</summary>
public sealed class TeamSubscriptions : IEnumerable<TeamSubscription>
{
    private readonly IReadOnlyList<TeamSubscription> subscriptions;

    private TeamSubscriptions(IEnumerable<TeamSubscription> subscriptions)
    {
        this.subscriptions = [.. subscriptions];
    }

    public static TeamSubscriptions None { get; } = new([]);

    public static TeamSubscriptions Of(IEnumerable<TeamSubscription> subscriptions) => new(subscriptions);

    /// <summary>
    /// These subscriptions with this subject, declared at this moment (NFR-03); unchanged when it is already subscribed,
    /// which keeps its first date.
    /// </summary>
    public TeamSubscriptions Declaring(SubscriptionSubject subject, DateTimeOffset at) =>
        Has(subject) ? this : new([.. subscriptions, new TeamSubscription(subject, at)]);

    /// <summary>These subscriptions without this subject; unchanged when it is not subscribed.</summary>
    public TeamSubscriptions Withdrawing(SubscriptionSubject subject) => new(subscriptions.Where(subscription => subscription.Subject != subject));

    /// <summary>Whether this subject is subscribed.</summary>
    public bool Has(SubscriptionSubject subject) => subscriptions.Any(subscription => subscription.Subject == subject);

    public IEnumerator<TeamSubscription> GetEnumerator() => subscriptions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
