namespace Foundry.Domain.TeamContext;

/// <summary>The identifier of a claim on an API, given by the entry point. It is no secret: whoever may not answer the claim learns nothing from it.</summary>
public sealed record ApiClaimId(Guid Value)
{
    public string Text => Value.ToString();
}
