namespace Foundry.Domain.ClientGeneration;

/// <summary>A touched call and its fix, or why it has none (FR-505).</summary>
public sealed record CallFix(TouchedCall Call, FixAnswer Answer)
{
    /// <summary>Whether a fix is proposed, and so counted and written on demand.</summary>
    public bool IsProposed() => Answer.Missing == MissingFix.None;

    internal RepositoryPath File => Call.Line.File;

    /// <summary>The same call, its fix refused: its guide does not apply to it.</summary>
    internal CallFix Refused() => this with { Answer = FixAnswer.Without(MissingFix.GuideNotApplicable) };

    /// <summary>Whether both fixes cannot be made to the same file.</summary>
    internal bool Conflicts(CallFix other) => File == other.File && Answer.Edits.Conflict(other.Answer.Edits);
}
