namespace Foundry.Domain.TeamContext;

/// <summary>The identifier of one decision on the validation by another team, given by the entry point.</summary>
public sealed record OtherTeamValidationDecisionId(Guid Value)
{
    public string Text => Value.ToString();
}
