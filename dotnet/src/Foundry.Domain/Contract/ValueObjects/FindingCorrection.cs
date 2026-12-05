namespace Foundry.Domain.Contract;

/// <summary>One finding of an audit and what its correction does (E1.9).</summary>
public sealed record FindingCorrection(Finding Finding, CorrectionVerdict Verdict)
{
    public bool Corrected() => Verdict.Outcome == CorrectionOutcome.Corrected;
}
