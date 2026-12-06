using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractCorrection;

/// <summary>
/// Ports ContractCorrectorTest.java: the rules of the corrected version of a contract (E1.9, E1.15) that the acceptance
/// scenarios do not pin down: how close a component must be to replace a reference, an operation that declared a client
/// error since the audit, an edit the editor refused, and the invariants of the edits.
/// </summary>
public sealed class ContractCorrectorTests
{
    private static readonly Site PostOrders = Site.Operation(new OperationKey("POST /orders"));
    private static readonly RuleCitation References = Citation("audit.references", RuleFamily.Validity);
    private static readonly RuleCitation ErrorResponses = Citation("audit.error-responses", RuleFamily.ErrorResponses);

    [Theory]
    [InlineData("Adress", "Address", 1)]
    [InlineData("Address", "Address", 0)]
    [InlineData("Ordre", "Order", 2)]
    [InlineData("", "Order", 5)]
    [InlineData("Order", "", 5)]
    [InlineData("Parcel", "Address", 6)]
    public void CountsTheLettersBetweenTwoSpellings(string from, string to, int letters) =>
        Assert.Equal(letters, new SpellingDistance(from, to).Letters());

    [Fact]
    public void ReplacesAReferenceOnlyByTheOneComponentOfItsKindAtMostTwoLettersAway()
    {
        var references = new ContractReferences(
            [],
            [
                "#/components/schemas/Address", "#/components/schemas/Address/properties",
                "#/components/responses/Adres", "#/components/schemas/Order", "#/components/schemas/Orders",
                "#/components/schemas/Ordre",
            ]);

        Assert.Equal("#/components/schemas/Address", references.ClosestDeclared("#/components/schemas/Adress"));
        Assert.Equal("#/components/schemas/Order", references.ClosestDeclared("#/components/schemas/Oder"));
        Assert.Null(references.ClosestDeclared("#/components/schemas/Orderz"));
        Assert.Null(references.ClosestDeclared("#/components/schemas/Parcel"));
        Assert.Null(references.ClosestDeclared("#/components/schemas/Ordrr"));
    }

    [Fact]
    public void NeverWeighsAPointerOfAnotherKindOrNestedInAComponent()
    {
        var references = new ContractReferences(
            [],
            ["#/components/schemas/Address", "#/components/schema/Adress", "#/components/schemas/Adr/ess"]);

        Assert.Equal("#/components/schemas/Address", references.ClosestDeclared("#/components/schemas/Adress"));
    }

    [Fact]
    public void NeverWeighsAPointerLongerThan256Characters()
    {
        var longName = "#/components/schemas/" + new string('A', 235);
        var references = new ContractReferences([], [longName]);

        Assert.Equal(longName, references.ClosestDeclared(longName[..^1] + "B"));
        Assert.Null(references.ClosestDeclared(longName + "B"));
    }

    [Fact]
    public void TwoLettersAwayIsCloseEnoughAndThreeIsNot()
    {
        var references = new ContractReferences([], ["#/components/schemas/Address"]);

        Assert.Equal("#/components/schemas/Address", references.ClosestDeclared("#/components/schemas/Adres"));
        Assert.Null(references.ClosestDeclared("#/components/schemas/Addr"));
    }

    [Fact]
    public void LeavesAnOperationThatDeclaredAClientErrorSinceTheAudit()
    {
        var now = Outline([new DeclaredResponse("201", ResponseBody.None), new DeclaredResponse("4XX", ResponseBody.None)], []);

        var plan = new ContractCorrector(now).Plan(new Findings([MissingErrorResponse()]));

        Assert.Equal([CorrectionOutcome.ContractChanged], plan.Values.Select(correction => correction.Verdict.Outcome));
        Assert.Empty(plan.Edits());
    }

    [Fact]
    public void AnEditTheEditorRefusedLeavesItsFindingAsItIs()
    {
        var now = Outline(
            [new DeclaredResponse("201", ResponseBody.None)],
            [new Reference("#/components/schemas/Adress", Location.Of(PostOrders, 20))]);
        var reference = new Finding(
            References,
            new Observation(FindingArguments.Of("#/components/schemas/Adress"), Locations.Of(Location.Of(PostOrders, 20))));
        var plan = new ContractCorrector(now).Plan(new Findings([reference, MissingErrorResponse()]));

        var applied = plan.Refusing([plan.Edits()[^1]]);

        Assert.Equal(2, plan.Corrected());
        Assert.Equal(1, applied.Corrected());
        Assert.Equal(["corrected", "layout-not-supported"], applied.Values.Select(correction => correction.Verdict.Outcome.Identifier()));
        Assert.Equal([plan.Edits()[0]], applied.Edits());
    }

    [Fact]
    public void AnEditIsTheOneOfACorrectedFindingAndChangesSomething()
    {
        var written = new Reference("#/components/schemas/Order", Location.Of(PostOrders, 20));

        Assert.Throws<ArgumentException>(() => new ReferenceReplacement(written, written.Target));
        Assert.Throws<ArgumentException>(() => new ReferenceReplacement(written, " "));
        Assert.Throws<ArgumentException>(() => new CorrectionVerdict(CorrectionOutcome.Corrected, null));
        Assert.Throws<ArgumentException>(() => new CorrectionVerdict(
            CorrectionOutcome.ContractChanged,
            new ResponseAddition(Location.Of(PostOrders, 8), AddedResponse.BadRequest)));
        Assert.Throws<ArgumentException>(() => new AddedResponse("400", " "));
        Assert.Throws<ArgumentException>(() => new AddedResponse(" ", "Bad request"));
        Assert.Equal(new Line(20), new ReferenceReplacement(written, "#/components/schemas/Orders").Line());
    }

    private static Finding MissingErrorResponse() =>
        new(ErrorResponses, new Observation(FindingArguments.None(), Locations.Of(Location.Of(PostOrders, 8))));

    private static ContractOutline Outline(IEnumerable<DeclaredResponse> responses, IEnumerable<Reference> references) =>
        new(
            ApiIdentity.Of("Order API", "1.3"),
            new OutlineBody(
                new OperationOutlines([new OperationOutline(Location.Of(PostOrders, 8), new DeclaredResponses([.. responses]))]),
                new ContractTerms(new ContractReferences(references, ["#/components/schemas/Address"]), new PropertyNames([]))));

    private static RuleCitation Citation(string rule, RuleFamily family) =>
        new(new RuleDescriptor(new RuleIdentity(rule, 1), family), RuleLevel.Error);
}
