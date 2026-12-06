namespace Foundry.Domain.Contract;

/// <summary>
/// Decides the minimal edit that brings a contract in line with each departure of its traffic (E2.10, E2.13): the values a
/// divergence names join the field's enumeration, none named leaves it as it is (<c>values-withheld</c>); a field the
/// traffic leaves out leaves its object's <c>required</c>; a status it answers is declared, « Observed response »; an
/// operation it uses and the contract does not document is added with its path parameters and its status. Every other
/// rule is never corrected from traffic alone: a type, a bound, an undeclared header or property cannot be told without
/// guessing. Pure and deterministic.
/// </summary>
public static class TrafficCorrector
{
    /// <summary>The rule of an operation the traffic uses and the contract does not document.</summary>
    public const string OperationNotDocumented = "operation-not-documented";

    /// <summary>The description of every response the traffic adds.</summary>
    public const string ObservedResponse = "Observed response";

    private const string ValueOutsideEnum = "value-outside-enum";
    private const string RequiredFieldAbsent = "required-field-absent";
    private const string StatusNotDeclared = "status-not-declared";

    /// <summary>One correction per departure, in their order.</summary>
    public static TrafficCorrectionPlan Plan(IEnumerable<ContractDeparture> departures) =>
        new([.. departures.Select(departure => new TrafficCorrection(departure, Verdict(departure)))]);

    private static CorrectionVerdict Verdict(ContractDeparture departure) =>
        departure.Cause.Rule switch
        {
            ValueOutsideEnum => Enumeration(departure),
            RequiredFieldAbsent => CorrectionVerdict.Corrected(new RequiredRelease(departure.Field)),
            StatusNotDeclared => CorrectionVerdict.Corrected(new StatusDeclaration(departure.Field.Operation, Observed(departure))),
            OperationNotDocumented => CorrectionVerdict.Corrected(new OperationAddition(
                departure.Field.Operation, new AddedOperation(departure.Field.Place.Trail.Names, Observed(departure)))),
            _ => CorrectionVerdict.Left(CorrectionOutcome.RuleNotCorrected),
        };

    private static CorrectionVerdict Enumeration(ContractDeparture departure) =>
        departure.Cause.Values.Count == 0
            ? CorrectionVerdict.Left(CorrectionOutcome.ValuesWithheld)
            : CorrectionVerdict.Corrected(new EnumExtension(departure.Field, departure.Cause.Values));

    private static AddedResponse Observed(ContractDeparture departure) => new(departure.Field.Place.Part, ObservedResponse);
}
