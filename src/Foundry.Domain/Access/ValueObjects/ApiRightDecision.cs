namespace Foundry.Domain.Access;

/// <summary>
/// One entry of the journal of the rights on single APIs: the right a group or a person is given on an API from now on, who
/// decided it and when. Appended, never rewritten.
/// </summary>
public sealed record ApiRightDecision(ApiRightChange Change, RoleTrace Trace);
