namespace Foundry.Domain.TeamContext;

/// <summary>What a decision does: it assigns this API to this team space, or withdraws it from it.</summary>
public sealed record ApiAssignmentChange(ApiAssignmentStep Step, ApiAssignment Subject);
