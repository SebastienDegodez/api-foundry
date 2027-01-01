namespace Foundry.Domain.Design;

/// <summary>
/// What the generation reports about a value instead of hiding it: in required-only mode, an object that requires no field
/// gives <c>{}</c> (<c>NoRequiredField</c>, E1.16); a scenario row value the contract rejects (<c>OutsideContract</c>,
/// E1.3); a value the sender masked that no rank of PRD §9 resolves (<c>MaskedValueToComplete</c>, E2.15); an observed text
/// that holds <c>{{</c>, kept as observed although Microcks reads it as a template (<c>ObservedTemplate</c>, E2.14); a
/// required property no rank of PRD §9 resolves and the contract alone does not give, left out for a person to complete
/// (<c>RequiredValueToComplete</c>, E1.8); a required boolean or error code, or a member of the Problem Details body of an
/// error, deduced from the contract alone, to review and never to take for final (<c>DeducedValueToReview</c>, E1.8, #625);
/// a required identifier numbered after its name, a generic value a person replaces (<c>GenericPlaceholder</c>, E1.8);
/// an identifier the team gives (a scenario's row, a dictionary) that another example of the operation already takes while
/// nothing else tells the two requests apart, kept as given (<c>SharedIdentifier</c>, PRD §5); a field of an answer of GraphQL
/// observed with arguments, which has no place in the example (<c>FieldWithArgumentsLeftOut</c>, E2.3); one its query did not ask for
/// (<c>FieldsNotAsked</c>, E2.3); an answer observed at a status the mock of GraphQL never gives (<c>StatusNotServed</c>, E2.3).
/// </summary>
public sealed record ValueNote(ValuePath Path, string Reason)
{
    internal const string NoRequiredField = "NoRequiredField";
    internal const string OutsideContract = "OutsideContract";
    internal const string MaskedValueToComplete = "MaskedValueToComplete";
    internal const string ObservedTemplate = "ObservedTemplate";
    internal const string RequiredValueToComplete = "RequiredValueToComplete";
    internal const string DeducedValueToReview = "DeducedValueToReview";
    internal const string GenericPlaceholder = "GenericPlaceholder";
    internal const string FieldWithArgumentsLeftOut = "FieldWithArgumentsLeftOut";
    internal const string FieldsNotAsked = "FieldsNotAsked";
    internal const string StatusNotServed = "StatusNotServed";
    internal const string SharedIdentifier = "SharedIdentifier";
}
