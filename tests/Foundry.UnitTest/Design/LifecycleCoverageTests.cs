using Foundry.Domain.Design;
using static Foundry.UnitTest.Design.LifecycleContracts;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The coverage of the lifecycles in transitions (E3.5, §14): possible, those the examples describe and those the team declares, each pair
/// once; covered, the described ones; missing, the declared ones no example describes.
/// </summary>
public sealed class LifecycleCoverageTests
{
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

    private static DeclaredTransitions Declared(params DeclaredTransition[] transitions) => new([.. transitions]);

    private static DeclaredTransition Status(string from, string to) => new("status", Transition(from, to));
}
