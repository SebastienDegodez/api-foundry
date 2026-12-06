namespace Foundry.Domain.Design;

/// <summary>A person confirms a proposed pattern as it is (E2.12).</summary>
public sealed record PathConfirmation(PathPattern Pattern) : IPathDecision
{
    public DecidedPattern? ApplyTo(DecidedPattern decided, ObservedPath path) =>
        decided.Status == PatternStatus.Proposed && decided.Pattern.Text() == Pattern.Text()
            ? new DecidedPattern(decided.Pattern, PatternStatus.Confirmed)
            : null;

    public bool KeepsFixed(ObservedPath path) => false;
}
