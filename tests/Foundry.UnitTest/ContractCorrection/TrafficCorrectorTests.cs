using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractCorrection;

/// <summary>
/// The minimal edit each departure of the traffic calls for (E2.10, E2.13), and what the plan becomes once the editor
/// refused some (from the Java TrafficCorrectorTest): the required field, the status and the refused edit are not reached
/// by divergence-follow-up.feature.
/// </summary>
public sealed class TrafficCorrectorTests
{
    private static readonly OperationKey Create = new("POST /orders");

    [Fact]
    public void EachRuleItCanTellFromTrafficIsCorrected()
    {
        var status = Departure("201", "body", ["status"], "value-outside-enum", ["\"SHIPPED\""]);
        var email = Departure("request", "body", ["customer", "email"], "required-field-absent", []);
        var accepted = Departure("202", "status", [], "status-not-declared", []);
        var history = new ContractDeparture(
            new DepartedField(new OperationKey("GET /orders/{orderId}/history"), new FieldPlace("200", new FieldTrail("path", ["orderId"]))),
            new DepartureCause(TrafficCorrector.OperationNotDocumented, []));

        var plan = TrafficCorrector.Plan([status, email, accepted, history]);

        Assert.Equal<IContractEdit>(
            [
                new EnumExtension(status.Field, ["\"SHIPPED\""]),
                new RequiredRelease(email.Field),
                new StatusDeclaration(Create, new AddedResponse("202", "Observed response")),
                new OperationAddition(new OperationKey("GET /orders/{orderId}/history"), new AddedOperation(["orderId"], new AddedResponse("200", "Observed response"))),
            ],
            plan.Edits());
        Assert.All(plan.Values, correction => Assert.True(correction.Corrected()));
    }

    [Fact]
    public void AnEnumerationWithoutANamedValueAndEveryOtherRuleAreLeftAsTheyAre()
    {
        var plan = TrafficCorrector.Plan(
        [
            Departure("201", "body", ["status"], "value-outside-enum", []),
            Departure("request", "body", ["total"], "value-outside-type", []),
        ]);

        Assert.Empty(plan.Edits());
        Assert.Equal([CorrectionOutcome.ValuesWithheld, CorrectionOutcome.RuleNotCorrected], plan.Values.Select(correction => correction.Verdict.Outcome));
        Assert.All(plan.Values, correction => Assert.False(correction.Corrected()));
    }

    [Fact]
    public void AnEditTheEditorRefusedLeavesItsDepartureAsItIs()
    {
        var status = Departure("201", "body", ["status"], "value-outside-enum", ["\"X\""]);
        var email = Departure("request", "body", ["email"], "required-field-absent", []);
        var plan = TrafficCorrector.Plan([status, email]);

        var applied = plan.Refusing([new RequiredRelease(email.Field)]);

        Assert.Equal<IContractEdit>([new EnumExtension(status.Field, ["\"X\""])], applied.Edits());
        Assert.Null(applied.Values[1].Verdict.Edit);
        Assert.Equal(CorrectionOutcome.LayoutNotSupported, applied.Values[1].Verdict.Outcome);
        Assert.Equal(plan, plan.Refusing([]));
    }

    private static ContractDeparture Departure(string part, string location, string[] names, string rule, string[] values) =>
        new(new DepartedField(Create, new FieldPlace(part, new FieldTrail(location, [.. names]))), new DepartureCause(rule, [.. values]));
}
