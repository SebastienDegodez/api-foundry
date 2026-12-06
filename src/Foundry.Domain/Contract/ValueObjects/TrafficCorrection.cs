namespace Foundry.Domain.Contract;

/// <summary>One departure of the traffic from a contract and what its correction does (E2.10, E2.13).</summary>
public sealed record TrafficCorrection(ContractDeparture Departure, CorrectionVerdict Verdict)
{
    public bool Corrected() => Verdict.Outcome == CorrectionOutcome.Corrected;
}
