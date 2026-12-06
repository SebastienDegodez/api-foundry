namespace Foundry.Application.Design;

/// <summary>
/// The follow-up of one divergence (E2.6, E2.10): the divergence, the treatment of its rule (<c>ignore</c>,
/// <c>signal</c>, <c>require-decision</c>), whether it raises an alert, when its pull request comes (<c>none</c>,
/// <c>on-demand</c>, <c>with-alert</c>, <c>only</c>), whether it awaits a person's decision, and the last choice on it
/// (<c>none</c> or the choice) with who made it and when.
/// </summary>
public sealed record FollowUpViewModel(
    DivergenceReference Divergence,
    string Treatment,
    bool Alert,
    string PullRequest,
    bool AwaitsDecision,
    string Choice,
    string? Decider,
    DateTimeOffset? DecidedAt);
