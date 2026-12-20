namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a divergence is (EP-001-S21): the rule of <c>diff.classifier v1</c> that found it, written as it names it
/// (<c>value-outside-enum</c>), and where it sits in the call.
/// </summary>
public sealed record DivergenceFinding(string Rule, DivergenceSite Site);
