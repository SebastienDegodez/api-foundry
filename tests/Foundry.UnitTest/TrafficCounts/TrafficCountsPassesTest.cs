using System.Globalization;
using Foundry.Domain.Design;
using static Foundry.Application.Design.TrafficCountsViewModel;
using static Foundry.UnitTest.TrafficCounts.PaymentsCounting;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// The passes of the traffic counts (EP-001-S09, FR-102, FR-103) on the cases no scenario reaches, through the counting
/// of a replica every ten minutes and the projector's sum, as the composition root wires them: each reception counted
/// once, a pass with nothing received writes nothing (light design, « Incrémental »), the counts of a replica nothing of
/// which is kept any more go (Q3), and of more than 64 response header names, the first 64 in ordinal order are judged
/// (§11 Données). Values of the story: payments-team, acme-payments 2.3.0, refunds.create.
/// </summary>
public sealed class TrafficCountsPassesTest
{
    private const string Refund = "{\"paymentId\":\"pay_31Fz9c\",\"amount\":2500}";

    [Fact]
    public void Two_exports_received_within_one_pass_are_each_counted_once()
    {
        var foundry = Counting();
        foundry.Start(Started);
        foundry.ReceiveRefunds(Started.AddMinutes(17), 2, Refund);
        foundry.ReceiveRefunds(Started.AddMinutes(18), 3, Refund);

        foundry.AdvanceTo(Started.AddHours(1));

        Assert.Equal(5, foundry.RefundsShown().Calls);
    }

    [Fact]
    public void A_pass_with_nothing_received_since_the_last_one_writes_nothing()
    {
        var foundry = Counting();
        foundry.Start(Started);
        foundry.ReceiveRefunds(Started.AddMinutes(17), 1, Refund);

        foundry.AdvanceTo(Started.AddHours(2));

        Assert.Equal(1, foundry.Volume.Saves);
    }

    [Fact]
    public void Of_more_than_64_response_header_names_the_first_64_in_ordinal_order_are_judged()
    {
        // 65 names: content-type, which the export always carries, and x-acme-00 to x-acme-63, given in reverse order;
        // refunds.create declares x-acme-01 to x-acme-62, so x-acme-00 is judged and x-acme-63, the 65th, is not.
        var acme = Enumerable.Range(0, 64).Select(number => "x-acme-" + number.ToString("00", CultureInfo.InvariantCulture)).ToList();
        var declared = new DeclaredHeaders(new Dictionary<string, IReadOnlyList<string>> { ["201"] = acme[1..^1] });
        var foundry = Counting(declared);
        foundry.Start(Started);
        foundry.ReceiveRefunds(Started.AddMinutes(17), 1, Refund, [.. Enumerable.Reverse(acme)]);

        foundry.AdvanceTo(Started.AddMinutes(30));

        Assert.Equal(
            ["201 header x-acme-00 header-not-declared"],
            foundry.RefundsShown().Divergences.Select(divergence => string.Join(' ', divergence.Part, divergence.Location, divergence.Field, divergence.Rule)));
    }

    [Fact]
    public void The_counts_of_a_replica_nothing_of_which_is_kept_go_and_its_operations_show_no_traffic_observed()
    {
        var foundry = Counting();
        foundry.Start(Started);
        foundry.ReceiveRefunds(Started.AddMinutes(17), 60, Refund);
        foundry.Restart(Started.AddMinutes(22));

        foundry.AdvanceTo(Started.AddDays(7).AddMinutes(70));

        Assert.Null(foundry.Volume.Find(PaymentsTeam, new ReplicaId("replica-1")));
        Assert.Equal(NoTrafficObserved, foundry.RefundsShown().Traffic);
    }
}
