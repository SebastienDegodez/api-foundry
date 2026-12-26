namespace Foundry.Domain.Access;

/// <summary>The identifier of a personal token, given by the entry point. It is no secret: it names the token in a list.</summary>
public sealed record PersonalTokenId(Guid Value)
{
    public string Text => Value.ToString();
}
