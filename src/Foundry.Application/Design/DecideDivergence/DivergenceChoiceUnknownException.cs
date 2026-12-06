namespace Foundry.Application.Design;

/// <summary>
/// Refusal of a divergence decision whose choice is none of <c>contract-outdated</c>, <c>implementation-suspect</c> and
/// <c>rule-ignored</c> (E2.10). Names no text it was given.
/// </summary>
public sealed class DivergenceChoiceUnknownException() : Exception(Reason)
{
    public const string Reason = "DivergenceChoiceUnknown";
}
