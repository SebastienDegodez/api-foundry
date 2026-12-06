namespace Foundry.Domain.Proposal;

/// <summary>
/// The explicit rule a team writes to let Foundry accept an item without a person (E4.3, E1.13): it holds the team's
/// valid confidence threshold and accepts an item whose score is present and not below it, whose values hold no
/// origin a person must judge (an AI's, a masked or an unknown one) and that carries no note of its producer. A team
/// that does not write the rule, or writes an invalid threshold, has none: nothing is accepted automatically.
/// </summary>
public sealed record AcceptanceRule(decimal Threshold)
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public decimal Threshold { get; } = Threshold is < 0 or > 1
        ? throw new ArgumentException("A threshold lies between 0 and 1", nameof(Threshold))
        : Threshold;

    internal bool Accepts(Provenance provenance)
    {
        ConfidenceScore confidence = provenance.Confidence();
        return confidence.Score() is not null && !confidence.IsBelow(Threshold) && !confidence.NeedsAPerson()
            && provenance.Notes().Count == 0;
    }

    internal DecisionReason ReasonFor(Provenance provenance)
    {
        // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
        decimal score = provenance.Confidence().Score() ?? throw new InvalidOperationException("No score");
        return new DecisionReason(ConfidenceScore.Plain(score) + " ≥ " + ConfidenceScore.Plain(Threshold));
    }
}
