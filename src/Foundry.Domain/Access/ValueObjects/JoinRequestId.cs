namespace Foundry.Domain.Access;

/// <summary>The identifier of a request to join a team space, given by the entry point. It is no secret: whoever may not answer the request learns nothing from it.</summary>
public sealed record JoinRequestId(Guid Value)
{
    public string Text => Value.ToString();
}
