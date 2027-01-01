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
    public async Task Two_exports_received_within_one_pass_are_each_counted_once()
    {
        var foundry = Counting();
        await foundry.Start(Started);
        await foundry.ReceiveRefunds(Started.AddMinutes(17), 2, Refund);
        await foundry.ReceiveRefunds(Started.AddMinutes(18), 3, Refund);

        await foundry.AdvanceTo(Started.AddHours(1));

        Assert.Equal(5, (await foundry.RefundsShown()).Calls);
    }

    [Fact]
    public async Task A_pass_with_nothing_received_since_the_last_one_writes_nothing()
    {
        var foundry = Counting();
        await foundry.Start(Started);
        await foundry.ReceiveRefunds(Started.AddMinutes(17), 1, Refund);

        await foundry.AdvanceTo(Started.AddHours(2));

        Assert.Equal(1, foundry.Volume.Saves);
    }

    // Microcks may answer one read of a pass and not the other: whichever is missing, the pass waits for the next one (#1234).
    [Theory]
    [InlineData("Contracts")]
    [InlineData("Labels")]
    public async Task A_pass_that_misses_the_contracts_or_the_labels_of_Microcks_leaves_its_receptions_to_the_next(string unanswered)
    {
        var foundry = Counting();
        foundry.SilenceMicrocks(Started.AddMinutes(15), Started.AddMinutes(25), Enum.Parse<CountingFoundry.MicrocksReads>(unanswered));
        await foundry.Start(Started);
        await foundry.ReceiveRefunds(Started.AddMinutes(17), 3, Refund);

        await foundry.AdvanceTo(Started.AddMinutes(20));
        Assert.Equal(0, foundry.Volume.Saves);
        await foundry.AdvanceTo(Started.AddMinutes(30));

        Assert.Equal(3, (await foundry.RefundsShown()).Calls);
    }

    // The traffic of a replica goes with it: its last pass counts what Foundry can bind, no later one would.
    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 3)]
    public async Task The_last_pass_of_a_replica_counts_what_it_can_bind_while_Microcks_does_not_answer(int countedBefore, int calls)
    {
        var foundry = Counting();
        foundry.CommitLedger();
        foundry.SilenceMicrocks(Started.AddMinutes(15), Started.AddMinutes(25));
        await foundry.Start(Started);
        await foundry.ReceiveLedgerRefunds(Started.AddMinutes(7), countedBefore, Refund);
        await foundry.ReceiveLedgerRefunds(Started.AddMinutes(17), 2, Refund);

        await foundry.Restart(Started.AddMinutes(19));

        Assert.Equal(calls, (await foundry.RefundsShown(Ledger)).Calls);
    }

    [Fact]
    public async Task Without_a_Microcks_to_wait_for_every_pass_counts()
    {
        var foundry = new CountingFoundry(withMicrocks: false);
        foundry.CommitLedger();
        await foundry.Start(Started);
        await foundry.ReceiveLedgerRefunds(Started.AddMinutes(17), 2, Refund);

        await foundry.AdvanceTo(Started.AddMinutes(20));

        Assert.Equal(2, (await foundry.RefundsShown(Ledger)).Calls);
    }

    [Fact]
    public async Task Of_more_than_64_response_header_names_the_first_64_in_ordinal_order_are_judged()
    {
        // 65 names: content-type, which the export always carries, and x-acme-00 to x-acme-63, given in reverse order;
        // refunds.create declares x-acme-01 to x-acme-62, so x-acme-00 is judged and x-acme-63, the 65th, is not.
        var acme = Enumerable.Range(0, 64).Select(number => "x-acme-" + number.ToString("00", CultureInfo.InvariantCulture)).ToList();
        var declared = new DeclaredHeaders(new Dictionary<string, IReadOnlyList<string>> { ["201"] = acme[1..^1] });
        var foundry = Counting(declared);
        await foundry.Start(Started);
        await foundry.ReceiveRefunds(Started.AddMinutes(17), 1, Refund, [.. Enumerable.Reverse(acme)]);

        await foundry.AdvanceTo(Started.AddMinutes(30));

        Assert.Equal(
            ["201 header x-acme-00 header-not-declared"],
            (await foundry.RefundsShown()).Divergences.Select(divergence => string.Join(' ', divergence.Part, divergence.Location, divergence.Field, divergence.Rule)));
    }

    [Fact]
    public async Task The_counts_of_a_replica_nothing_of_which_is_kept_go_and_its_operations_show_no_traffic_observed()
    {
        var foundry = Counting();
        await foundry.Start(Started);
        await foundry.ReceiveRefunds(Started.AddMinutes(17), 60, Refund);
        await foundry.Restart(Started.AddMinutes(22));

        await foundry.AdvanceTo(Started.AddDays(7).AddMinutes(70));

        Assert.Null(foundry.Volume.Find(PaymentsTeam, new ReplicaId("replica-1")));
        Assert.Equal(NoTrafficObserved, (await foundry.RefundsShown()).Traffic);
    }
}
