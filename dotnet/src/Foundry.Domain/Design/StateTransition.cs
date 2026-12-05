namespace Foundry.Domain.Design;

/// <summary>A transition between two states of a resource (E3.5): <c>PENDING</c> to <c>PAID</c>.</summary>
public sealed record StateTransition(string From, string To)
{
    /// <summary><c>PENDING → PAID</c>.</summary>
    public string Text() => From + " → " + To;
}
