namespace Foundry.Domain.Design;

/// <summary>
/// What the generation reports about a value instead of hiding it: in required-only mode, an object that requires no field
/// gives <c>{}</c> (<c>NoRequiredField</c>, E1.16); a scenario row value the contract rejects (<c>OutsideContract</c>,
/// E1.3); a value the sender masked that no rank of PRD §9 resolves (<c>MaskedValueToComplete</c>, E2.15); an observed text
/// that holds <c>{{</c>, kept as observed although Microcks reads it as a template (<c>ObservedTemplate</c>, E2.14).
/// </summary>
public sealed record ValueNote(ValuePath Path, string Reason)
{
    internal const string NoRequiredField = "NoRequiredField";
    internal const string OutsideContract = "OutsideContract";
    internal const string MaskedValueToComplete = "MaskedValueToComplete";
    internal const string ObservedTemplate = "ObservedTemplate";
}
