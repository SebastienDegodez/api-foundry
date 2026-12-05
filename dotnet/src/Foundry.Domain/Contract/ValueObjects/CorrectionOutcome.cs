namespace Foundry.Domain.Contract;

/// <summary>
/// What became of one finding when its contract was corrected (E1.9, E1.15): corrected; or left as it is because no
/// component is close to the reference, because the place is not written in block YAML, because the contract changed
/// since the audit, or because its rule is never corrected automatically; or, for an enumeration the traffic leaves,
/// because none of its values can be named (E2.10, §11 Données); or, for an operation the traffic uses and the contract
/// does not document, because its path pattern is only proposed (E2.12, E2.13).
/// </summary>
public enum CorrectionOutcome
{
    Corrected,
    NoCloseComponent,
    LayoutNotSupported,
    ContractChanged,
    RuleNotCorrected,
    ValuesWithheld,
    PatternNotConfirmed,
}

/// <summary>What a <see cref="CorrectionOutcome"/> says.</summary>
public static class CorrectionOutcomeExtensions
{
    /// <summary>The outcome as written: <c>no-close-component</c>.</summary>
    public static string Identifier(this CorrectionOutcome outcome) =>
        string.Concat(outcome.ToString().Select((letter, index) => index > 0 && char.IsUpper(letter) ? "-" + char.ToLowerInvariant(letter) : char.ToLowerInvariant(letter).ToString()));
}
