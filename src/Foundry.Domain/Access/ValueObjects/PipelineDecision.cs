namespace Foundry.Domain.Access;

/// <summary>One entry of the journal of the trusted pipelines (EP-007): what was decided, by whom and when. Appended, never rewritten.</summary>
public sealed record PipelineDecision(PipelineChange Change, RoleTrace Trace);
