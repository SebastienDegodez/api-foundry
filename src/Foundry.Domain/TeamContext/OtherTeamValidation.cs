using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// Whether a person of another team may validate a claim on an API (A4.7): the decisions of the administrators of the instance, in the order
/// they were recorded. The last one holds; active until one is taken.
/// </summary>
public sealed class OtherTeamValidation
{
    private readonly IReadOnlyList<OtherTeamValidationDecision> decisions;

    private OtherTeamValidation(IEnumerable<OtherTeamValidationDecision> decisions)
    {
        this.decisions = [.. decisions];
    }

    /// <summary>What these decisions leave, in the order they were recorded.</summary>
    public static OtherTeamValidation Of(IEnumerable<OtherTeamValidationDecision> decisions) => new(decisions);

    /// <summary>Whether it holds now.</summary>
    public bool IsActive() => decisions.Count == 0 || decisions[^1].Active;

    /// <summary>Every decision, the most recent first.</summary>
    public IReadOnlyList<OtherTeamValidationDecision> Journal() => [.. decisions.Reverse()];

    /// <summary>The version of what holds now.</summary>
    public SettingVersion Version() => new(decisions.Count);

    /// <summary>The decision that leaves it so; none when it already is, or when nothing is said.</summary>
    public OtherTeamValidationDecision? Decide(bool? active, ApiAssignmentTrace trace) =>
        active is { } chosen && chosen != IsActive() ? new OtherTeamValidationDecision(chosen, trace) : null;

    /// <summary>Refuses, with <see cref="ClaimNotTheirsToValidateException"/>, a person of another team while it is disabled.</summary>
    public void RequireActive()
    {
        if (!IsActive())
        {
            throw new ClaimNotTheirsToValidateException(ClaimObstacle.OtherTeamValidationDisabled);
        }
    }
}
