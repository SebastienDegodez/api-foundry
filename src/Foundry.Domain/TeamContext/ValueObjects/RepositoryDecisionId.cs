namespace Foundry.Domain.TeamContext;

/// <summary>The identifier of one decision on the repositories of a team space, given by the entry point: the journal keeps it once.</summary>
public sealed record RepositoryDecisionId(Guid Value)
{
    public string Text => Value.ToString();
}
