using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The values a team space proposes for promotion (E4.2): confirmed at least 3 times, never discarded, not held yet by a
/// file of <c>.foundry/memory/</c>, the most confirmed first. Port of TeamMemoryTest.java.
/// </summary>
public sealed class TeamMemoryTests
{
    private static readonly LearnedValue Customer = Learned("customer.id", "CUS-20931");
    private static readonly LearnedValue Other = Learned("customer.id", "CUS-00000");
    private static readonly LearnedValue Status = Learned("order.status", "SOLD_OUT");
    private static readonly MemoryFiles None = new([]);

    [Fact]
    public void AValueConfirmedThreeTimesIsProposedWithItsConfirmations()
    {
        var memory = Memory(Confirmed(Customer, 3), Confirmed(Other, 2));

        Assert.Equal([new MemoryProposal(Customer, new Confirmations(3))], memory.Proposals(None));
        Assert.Equal(new MemoryProposal(Customer, new Confirmations(3)), memory.Proposal(Customer, None));
        Assert.Null(memory.Proposal(Other, None));
    }

    // « dans 3 propositions »: one proposal corrected three times is one confirmation
    [Fact]
    public void AValueCountsOneConfirmationPerProposal()
    {
        var memory = new TeamMemory(
        [
            MemoryEntry.Confirmed(Customer, "p1"), MemoryEntry.Confirmed(Customer, "p1"),
            MemoryEntry.Confirmed(Customer, "p1"), MemoryEntry.Confirmed(Customer, "p2"),
        ]);

        Assert.Empty(memory.Proposals(None));
        Assert.Equal(
            [new MemoryProposal(Customer, new Confirmations(3))],
            new TeamMemory([.. memory.Entries, MemoryEntry.Confirmed(Customer, "p3")]).Proposals(None));
    }

    [Fact]
    public void AMarkWithoutProposalNamesNone()
    {
        Assert.Equal("", new MemoryMark(MemoryVerdict.Confirmed, null).Proposal);
        Assert.Equal(MemoryVerdict.Discarded, MemoryEntry.Discarded(Customer).Verdict);
        Assert.Equal("p1", MemoryEntry.Confirmed(Customer, "p1").Proposal);
    }

    /// <summary>.NET only: the memory decides what a correction adds, never its caller (check then act inside the aggregate).</summary>
    [Fact]
    public void ACorrectionConfirmsAValueUnlessItWasDiscarded()
    {
        var memory = Memory([MemoryEntry.Discarded(Other)]);

        Assert.Equal(MemoryEntry.Confirmed(Customer, "p1"), memory.Confirm(Customer, "p1"));
        Assert.Null(memory.Confirm(Other, "p1"));
    }

    [Fact]
    public void TheMostConfirmedComeFirstThenByFieldAndValue()
    {
        List<MemoryEntry> entries = [];
        entries.AddRange(Confirmed(Other, 3));
        entries.AddRange(Confirmed(Status, 4));
        entries.AddRange(Confirmed(Customer, 3));
        entries.AddRange(Confirmed(Learned("address.zip", "ZZZ"), 3));
        entries.Reverse();

        Assert.Equal(
            [Status, Learned("address.zip", "ZZZ"), Other, Customer],
            new TeamMemory([.. entries]).Proposals(None).Select(proposal => proposal.Value).ToList());
    }

    [Fact]
    public void ADiscardedValueIsNeverProposedAgain()
    {
        List<MemoryEntry> entries = [.. Confirmed(Customer, 3), MemoryEntry.Discarded(Customer), .. Confirmed(Customer, 2)];
        var memory = new TeamMemory([.. entries]);

        Assert.Empty(memory.Proposals(None));
        Assert.True(memory.Discards(Customer));
        Assert.False(memory.Discards(Other));
    }

    [Fact]
    public void AValueAFileOfTheMemoryHoldsForItsFieldIsNotProposed()
    {
        var memory = Memory(Confirmed(Customer, 3), Confirmed(Status, 3));
        var files = new MemoryFiles(
        [
            new TeamDictionary(new DictionaryName("customers.yaml"), "Customer.Id", ["CUS-20931"]),
            new TeamDictionary(new DictionaryName("other.yaml"), "status", ["SOLD_OUT"]),
        ]);

        Assert.Equal([Status], memory.Proposals(files).Select(proposal => proposal.Value).ToList());
    }

    [Fact]
    public void TheFileOfAFieldIsTheFirstNamedAfterIt()
    {
        var files = new MemoryFiles(
        [
            new TeamDictionary(new DictionaryName("a.yaml"), "status", ["x"]),
            new TeamDictionary(new DictionaryName("b.yaml"), "customer.id", ["CUS-1"]),
            new TeamDictionary(new DictionaryName("c.yaml"), "customer.id", ["CUS-2"]),
        ]);

        Assert.Equal(new DictionaryName("b.yaml"), files.FileFor(new MemoryField("customer.id")));
        Assert.Null(files.FileFor(new MemoryField("order.id")));
        Assert.False(files.Hold(Learned("status", "CUS-1")));
        Assert.True(files.Hold(Learned("customer.id", "CUS-2")));
    }

    // A file named after the field that holds another field is not overwritten
    [Fact]
    public void ANewFileTakesTheFirstFreeNameOfItsField()
    {
        var status = new MemoryField("order.status");

        Assert.Equal(new DictionaryName("order.status.yaml"), None.NewFileFor(status));
        Assert.Equal(
            new DictionaryName("order.status-3.yaml"),
            new MemoryFiles(
            [
                new TeamDictionary(new DictionaryName("Order.Status.yaml"), "other", ["x"]),
                new TeamDictionary(new DictionaryName("order.status-2.yaml"), "another", ["y"]),
            ]).NewFileFor(status));
    }

    [Fact]
    public void TheThresholdIsThreeConfirmations()
    {
        Assert.Equal(new Confirmations(3), Confirmations.Threshold());
        Assert.True(new Confirmations(3).ReachThreshold());
        Assert.False(new Confirmations(2).ReachThreshold());
    }

    private static TeamMemory Memory(params IReadOnlyList<MemoryEntry>[] confirmations) =>
        new([.. confirmations.SelectMany(entries => entries)]);

    private static List<MemoryEntry> Confirmed(LearnedValue value, int times) =>
        [.. Enumerable.Range(0, times).Select(proposal => MemoryEntry.Confirmed(value, "proposal-" + proposal))];

    private static LearnedValue Learned(string field, string value) => LearnedValue.Named(field, value)!;

    // The discards are shared with the values observed in traffic (E4.7): each value once, in journal order, never a
    // confirmed one
    [Fact]
    public void GivesEachDiscardedValueOnceInJournalOrder()
    {
        var memory = new TeamMemory(
        [
            MemoryEntry.Discarded(Status), MemoryEntry.Confirmed(Customer, "p1"),
            MemoryEntry.Discarded(Other), MemoryEntry.Discarded(Status),
        ]);

        Assert.Equal([Status, Other], memory.Discarded());
    }
}
