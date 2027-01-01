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

    // Microcks may answer one read of a pass and not the other: whichever is missing, the calls it alone could bind wait.
    [Theory]
    [InlineData("Contracts")]
    [InlineData("Labels")]
    public async Task A_pass_that_misses_the_contracts_or_the_labels_of_Microcks_leaves_the_calls_it_cannot_bind_to_the_next(string unanswered)
    {
        var foundry = Counting();
        foundry.SilenceMicrocks(Started.AddMinutes(15), Started.AddMinutes(25), Enum.Parse<CountingFoundry.MicrocksReads>(unanswered));
        await foundry.Start(Started);
        await foundry.ReceiveRefunds(Started.AddMinutes(17), 3, Refund);

        await foundry.AdvanceTo(Started.AddMinutes(20));
        Assert.Null((await foundry.RefundsShown()).Calls);
        await foundry.AdvanceTo(Started.AddMinutes(30));

        Assert.Equal(3, (await foundry.RefundsShown()).Calls);
    }

    // Of the calls received at one moment, those of a flow bound to none wait and no other.
    [Fact]
    public async Task While_Microcks_does_not_answer_the_calls_of_the_repository_contracts_are_counted_at_once()
    {
        var foundry = Counting();
        foundry.CommitLedger();
        foundry.SilenceMicrocks(Started.AddMinutes(15), Started.AddMinutes(25));
        await foundry.Start(Started);
        await foundry.ReceiveRefunds(Started.AddMinutes(17), 3, Refund);
        await foundry.ReceiveLedgerRefunds(Started.AddMinutes(17), 2, Refund);

        await foundry.AdvanceTo(Started.AddMinutes(20));
        Assert.Equal(2, (await foundry.RefundsShown(Ledger)).Calls);
        await foundry.AdvanceTo(Started.AddMinutes(50));

        Assert.Equal((3, 2), ((await foundry.RefundsShown()).Calls, (await foundry.RefundsShown(Ledger)).Calls));
    }

    // A HAR file names no flow: its calls reach every API their path matches, those of Microcks once it answers.
    [Fact]
    public async Task The_calls_of_a_HAR_file_are_counted_once_for_each_API_though_Microcks_answers_later()
    {
        var foundry = Counting();
        foundry.CommitLedger();
        foundry.SilenceMicrocks(Started.AddMinutes(15), Started.AddMinutes(35));
        await foundry.Start(Started);
        await foundry.Import(Started.AddMinutes(17), PaymentsTeam, [new("POST", "/refunds", 201, Refund, string.Empty)]);

        await foundry.AdvanceTo(Started.AddMinutes(20));
        Assert.Equal(1, (await foundry.RefundsShown(Ledger)).Calls);
        await foundry.AdvanceTo(Started.AddMinutes(60));

        Assert.Equal((1, 1), ((await foundry.RefundsShown()).Calls, (await foundry.RefundsShown(Ledger)).Calls));
    }

    // The repository answers the first pass of the silence and not the second.
    [Fact]
    public async Task A_call_that_waits_is_not_counted_again_for_an_API_that_was_out_of_reach_meanwhile()
    {
        var foundry = Counting();
        foundry.CommitLedger();
        foundry.SilenceMicrocks(Started.AddMinutes(15), Started.AddMinutes(35));
        await foundry.Start(Started);
        await foundry.Import(Started.AddMinutes(17), PaymentsTeam, [new("POST", "/refunds", 201, Refund, string.Empty)]);

        await foundry.AdvanceTo(Started.AddMinutes(20));
        foundry.DeleteLedger();
        await foundry.AdvanceTo(Started.AddMinutes(30));
        foundry.CommitLedger();
        await foundry.AdvanceTo(Started.AddMinutes(40));

        Assert.Equal((1, 1), ((await foundry.RefundsShown()).Calls, (await foundry.RefundsShown(Ledger)).Calls));
    }

    // Without its labels, payments-ledger is bound by its name; with them, its flow is bound to acme-payments.
    [Fact]
    public async Task A_call_counted_for_an_API_is_not_counted_for_another_the_labels_bind_it_to_later()
    {
        var foundry = Counting(AcmePayments.Identity, Ledger);
        foundry.Label(Ledger, "foundry-service-version=9");
        foundry.BindFlow(AcmePayments.Identity, Ledger.Name.Value);
        foundry.SilenceMicrocks(Started.AddMinutes(15), Started.AddMinutes(25), CountingFoundry.MicrocksReads.Labels);
        await foundry.Start(Started);
        await foundry.ReceiveLedgerRefunds(Started.AddMinutes(17), 2, Refund);

        await foundry.AdvanceTo(Started.AddMinutes(40));

        Assert.Equal((null, 2), ((await foundry.RefundsShown()).Calls, (await foundry.RefundsShown(Ledger)).Calls));
    }

    [Fact]
    public async Task An_API_in_both_Microcks_and_the_repository_counts_each_call_once()
    {
        var foundry = Counting(AcmePayments.Identity, Ledger);
        foundry.CommitLedger();
        await foundry.Start(Started);
        await foundry.ReceiveLedgerRefunds(Started.AddMinutes(17), 2, Refund);

        await foundry.AdvanceTo(Started.AddMinutes(20));

        Assert.Equal(2, (await foundry.RefundsShown(Ledger)).Calls);
    }

    [Fact]
    public async Task A_call_that_waits_is_counted_by_the_pass_that_follows_one_whose_counts_were_not_written()
    {
        var foundry = Counting();
        foundry.CommitLedger();
        foundry.SilenceMicrocks(Started.AddMinutes(15), Started.AddMinutes(35));
        await foundry.Start(Started);
        await foundry.Import(Started.AddMinutes(17), PaymentsTeam, [new("POST", "/refunds", 201, Refund, string.Empty)]);

        foundry.Volume.FailsNext = true;
        await Assert.ThrowsAsync<IOException>(() => foundry.AdvanceTo(Started.AddMinutes(20)));
        await foundry.AdvanceTo(Started.AddMinutes(40));

        Assert.Equal((1, 1), ((await foundry.RefundsShown()).Calls, (await foundry.RefundsShown(Ledger)).Calls));
    }

    [Fact]
    public async Task Calls_that_go_on_waiting_write_nothing_more()
    {
        var foundry = Counting();
        foundry.SilenceMicrocks(Started.AddMinutes(15), Started.AddHours(2));
        await foundry.Start(Started);
        await foundry.ReceiveRefunds(Started.AddMinutes(17), 1, Refund);

        await foundry.AdvanceTo(Started.AddHours(1));

        Assert.Equal(1, foundry.Volume.Saves);
    }

    // No Microcks will ever tell more: a pass is final, as when Microcks answers.
    [Fact]
    public async Task Without_a_Microcks_configured_no_call_waits()
    {
        var foundry = new CountingFoundry(withMicrocks: false);
        await foundry.Start(Started);
        await foundry.ReceiveLedgerRefunds(Started.AddMinutes(17), 2, Refund);
        await foundry.AdvanceTo(Started.AddMinutes(20));

        foundry.CommitLedger();
        await foundry.ReceiveLedgerRefunds(Started.AddMinutes(27), 1, Refund);
        await foundry.AdvanceTo(Started.AddMinutes(30));

        Assert.Equal(1, (await foundry.RefundsShown(Ledger)).Calls);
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
