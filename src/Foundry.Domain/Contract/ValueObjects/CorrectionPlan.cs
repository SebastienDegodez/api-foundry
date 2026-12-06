using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The corrections of one contract, one per finding of its audit, in the order of the findings (E1.9, E1.15).</summary>
public sealed record CorrectionPlan(ValueList<FindingCorrection> Values)
{
    /// <summary>The edits of the corrected findings, in the order of the findings.</summary>
    public IReadOnlyList<IContractEdit> Edits() => [.. Values.Select(correction => correction.Verdict.Edit).OfType<IContractEdit>()];

    /// <summary>
    /// This plan once the editor applied it: an edit it could not apply leaves its finding as it is,
    /// <see cref="CorrectionOutcome.LayoutNotSupported"/>.
    /// </summary>
    public CorrectionPlan Refusing(IReadOnlyList<IContractEdit> refused) =>
        new([.. Values.Select(correction => Refused(correction, refused))]);

    /// <summary>How many findings are corrected.</summary>
    public long Corrected() => Values.Count(correction => correction.Corrected());

    private static FindingCorrection Refused(FindingCorrection correction, IReadOnlyList<IContractEdit> refused) =>
        correction.Verdict.Edit is { } edit && refused.Contains(edit)
            ? new FindingCorrection(correction.Finding, CorrectionVerdict.Left(CorrectionOutcome.LayoutNotSupported))
            : correction;
}
