namespace Foundry.Domain.TeamContext;

/// <summary>The identifier of one decision on the assignment of an API, given by the entry point: the journal keeps it once.</summary>
public sealed record ApiAssignmentDecisionId(Guid Value)
{
    public string Text => Value.ToString();
}
