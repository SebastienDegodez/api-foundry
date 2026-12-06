using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The corrections that bring a contract in line with its traffic, one per departure, in their order (E2.10, E2.13).</summary>
public sealed record TrafficCorrectionPlan(ValueList<TrafficCorrection> Values)
{
    /// <summary>The edits of the corrected departures, in their order.</summary>
    public IReadOnlyList<IContractEdit> Edits() => [.. Values.Select(correction => correction.Verdict.Edit).OfType<IContractEdit>()];

    /// <summary>
    /// This plan once the editor applied it: an edit it could not apply leaves its departure as it is,
    /// <see cref="CorrectionOutcome.LayoutNotSupported"/>.
    /// </summary>
    public TrafficCorrectionPlan Refusing(IReadOnlyList<IContractEdit> refused) =>
        new([.. Values.Select(correction => Refused(correction, refused))]);

    private static TrafficCorrection Refused(TrafficCorrection correction, IReadOnlyList<IContractEdit> refused) =>
        correction.Verdict.Edit is { } edit && refused.Contains(edit)
            ? new TrafficCorrection(correction.Departure, CorrectionVerdict.Left(CorrectionOutcome.LayoutNotSupported))
            : correction;
}
