namespace Foundry.Domain.Access;

/// <summary>
/// The identifier of one decision on a role, given by the entry point: the journal keeps it once, so that the same decision
/// sent twice is recorded once.
/// </summary>
public sealed record RoleDecisionId(Guid Value)
{
    public string Text => Value.ToString("N");
}
