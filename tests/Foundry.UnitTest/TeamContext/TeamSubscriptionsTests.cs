using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The subscriptions a team space declares (#561, FR-303, NFR-03): a subject named within its bounds, declared once with its
/// first date, withdrawn at any time, one subject at a time (Q1).
/// </summary>
public sealed class TeamSubscriptionsTests
{
    private static readonly DateTimeOffset Declared = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(" acme-payments ", " refunds.create ", "acme-payments", "refunds.create")]
    [InlineData("acme-payments", null, "acme-payments", null)]
    [InlineData("acme-payments", "  ", "acme-payments", null)]
    public void A_subject_is_named_trimmed_without_operation_for_the_whole_api(string api, string? operation, string named, string? covered)
    {
        Assert.Equal(new SubscriptionSubject(new ApiName(named), covered), SubscriptionSubject.Named(api, operation));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(" ", "refunds.create")]
    [InlineData("acme\u0007payments", null)]
    [InlineData("acme-payments", "refunds\ncreate")]
    public void A_blank_api_or_a_name_holding_a_control_character_is_no_subject(string? api, string? operation)
    {
        Assert.Null(SubscriptionSubject.Named(api, operation));
    }

    [Fact]
    public void A_name_is_bounded()
    {
        var longest = new string('a', SubscriptionSubject.Longest);

        Assert.NotNull(SubscriptionSubject.Named(longest, longest));
        Assert.Null(SubscriptionSubject.Named(longest + "a", null));
        Assert.Null(SubscriptionSubject.Named("acme-payments", longest + "a"));
    }

    [Fact]
    public void Declaring_a_subject_again_keeps_its_first_date()
    {
        var refunds = SubscriptionSubject.Named("acme-payments", "refunds.create")!;
        var whole = SubscriptionSubject.Named("acme-payments", null)!;

        var subscriptions = TeamSubscriptions.None.Declaring(refunds, Declared).Declaring(whole, Declared.AddDays(1)).Declaring(refunds, Declared.AddDays(2));

        Assert.Equal([new TeamSubscription(refunds, Declared), new TeamSubscription(whole, Declared.AddDays(1))], subscriptions);
        Assert.True(subscriptions.Has(whole));
    }

    [Fact]
    public void Withdrawing_removes_that_subject_alone_and_a_subject_not_subscribed_changes_nothing()
    {
        var refunds = SubscriptionSubject.Named("acme-payments", "refunds.create")!;
        var whole = SubscriptionSubject.Named("acme-payments", null)!;
        var subscriptions = TeamSubscriptions.Of([new TeamSubscription(refunds, Declared), new TeamSubscription(whole, Declared)]);

        Assert.Equal([new TeamSubscription(refunds, Declared)], subscriptions.Withdrawing(whole));
        Assert.Equal(subscriptions, subscriptions.Withdrawing(SubscriptionSubject.Named("acme-orders", null)!));
        Assert.False(subscriptions.Withdrawing(refunds).Has(refunds));
    }
}
