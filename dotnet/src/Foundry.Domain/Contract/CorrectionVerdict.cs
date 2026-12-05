namespace Foundry.Domain.Contract;

/// <summary>The outcome of one finding's correction and, when it is corrected, the edit that corrects it (E1.9).</summary>
public sealed record CorrectionVerdict
{
    /// <summary>The reason given when an edit goes with another outcome than corrected, or none with it.</summary>
    public const string OnlyCorrectedHasEdit = "only-a-corrected-finding-has-an-edit";

    public CorrectionVerdict(CorrectionOutcome outcome, IContractEdit? edit)
    {
        Outcome = outcome;
        Edit = (edit is not null) == (outcome == CorrectionOutcome.Corrected)
            ? edit
            : throw new ArgumentException(OnlyCorrectedHasEdit, nameof(edit));
    }

    public CorrectionOutcome Outcome { get; }

    /// <summary>The edit that corrects the finding; none unless it is corrected.</summary>
    public IContractEdit? Edit { get; }

    public static CorrectionVerdict Corrected(IContractEdit edit) => new(CorrectionOutcome.Corrected, edit);

    public static CorrectionVerdict Left(CorrectionOutcome outcome) => new(outcome, null);
}
