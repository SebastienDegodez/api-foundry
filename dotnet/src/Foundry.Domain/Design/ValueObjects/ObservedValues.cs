namespace Foundry.Domain.Design;

/// <summary>What an observed call carries that a field of its contract may be read from (E2.16): its path and query values, and its bodies.</summary>
internal sealed record ObservedValues(ObservedParameters Parameters, ObservedBodies Bodies)
{
    internal ExampleValue? Parameter(string name) => Parameters.Named(name);

    internal ObservedDocument Body(CallSide side) => side.DocumentIn(Bodies);
}
