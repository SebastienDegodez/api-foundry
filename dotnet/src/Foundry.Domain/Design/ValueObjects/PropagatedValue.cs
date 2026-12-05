namespace Foundry.Domain.Design;

/// <summary>
/// A parameter of a step and the value an earlier step's example gives it (E3.4, E3.8): the identifier one step creates
/// is the one the next ones consume.
/// </summary>
public sealed record PropagatedValue(string Parameter, PropagatedSource Source)
{
    public string Value() => Source.Value;
}
