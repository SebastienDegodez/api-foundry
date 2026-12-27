namespace Foundry.Domain.TeamContext;

/// <summary>
/// One entry of the journal of the validation by another team (A4.7, principle 7): whether it is active from then on, who decided it and
/// when. Appended, never rewritten.
/// </summary>
public sealed record OtherTeamValidationDecision(bool Active, ApiAssignmentTrace Trace);
