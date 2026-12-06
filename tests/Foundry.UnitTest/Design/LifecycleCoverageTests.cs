using Foundry.Domain.Design;
using static Foundry.UnitTest.Design.LifecycleContracts;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The coverage of the lifecycles in transitions (E3.5, §14): possible, those the examples describe and those the team
/// declares, each pair once; covered, the described ones; missing, the declared ones no example describes. Port of LifecycleCoverageTest.java.
/// </summary>
public sealed class LifecycleCoverageTests
{
    [Fact]
    public void ADeclaredTransitionNoExampleDescribesIsPossibleAndMissing()
    {
        var coverage = StateTransitionsV1.Lifecycles(Linked(Orders())).Coverage(
            Declared(Status("PENDING", "PAID"), Status("PAID", "SHIPPED"), Status("PENDING", "CANCELLED"), Status("PENDING", "CANCELLED")));

        Assert.Equal(new TransitionTally(2, 3), coverage.Tally);
        Assert.Equal([Status("PENDING", "CANCELLED")], coverage.Missing);
    }

    [Fact]
    public void TheDescribedTransitionsAloneAreAllCovered()
    {
        var coverage = StateTransitionsV1.Lifecycles(Linked(Orders())).Coverage(DeclaredTransitions.None());

        Assert.Equal(new TransitionTally(2, 2), coverage.Tally);
        Assert.Empty(coverage.Missing);
    }

    [Fact]
    public void ADeclaredTransitionBelongsToTheFirstLifecycleOfItsFieldThatEnumeratesItsFromElseItsTo()
    {
        var refunds = new EnumeratedField("status", ["REFUNDED", "SETTLED"]);
        var lifecycles = StateTransitionsV1.Lifecycles(Linked(Contract(
            Operation("POST /orders", "createOrder", [LifecycleContracts.Status], []),
            Operation("POST /refunds", "createRefund", [refunds], []))));
        var orders = lifecycles.Items[0];
        var refundLifecycle = lifecycles.Items[^1];
        DeclaredTransition[] all =
        [
            Status("SETTLED", "PAID"),
            Status("LOST", "REFUNDED"),
            Status("LOST", "FOUND"),
            new DeclaredTransition("phase", Transition("PENDING", "PAID")),
            Status("PAID", "SETTLED"),
        ];
        var declared = new DeclaredTransitions([.. all]);

        Assert.Equal([Status("PAID", "SETTLED")], declared.Of(orders, lifecycles.Items));
        Assert.Equal([Status("SETTLED", "PAID"), Status("LOST", "REFUNDED")], declared.Of(refundLifecycle, lifecycles.Items));
        Assert.Equal(new TransitionTally(0, 3), lifecycles.Coverage(declared).Tally);
    }

    [Fact]
    public void NoLifecycleReportsNoneOnNone()
    {
        var coverage = StateTransitionsV1
            .Lifecycles(Linked(Contract(Operation("GET /health", "health", [], []))))
            .Coverage(Declared(Status("PENDING", "PAID")));

        Assert.Equal(new TransitionTally(0, 0), coverage.Tally);
        Assert.Empty(coverage.Missing);
    }

    private static DeclaredTransitions Declared(params DeclaredTransition[] transitions) => new([.. transitions]);

    private static DeclaredTransition Status(string from, string to) => new("status", Transition(from, to));
}
