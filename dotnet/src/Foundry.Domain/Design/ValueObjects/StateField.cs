using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The field that holds the state of a resource (E3.5, §8): a top-level property of a success body the contract
/// enumerates, named <c>status</c> or <c>state</c>, or ending with it, letters and digits only, case ignored
/// (<c>orderStatus</c>); its states are the enumerated values, in contract order.
/// </summary>
public sealed record StateField(EnumeratedField Field)
{
    private static readonly ValueList<string> Endings = new[] { "status", "state" }.ToValueList();

    private const string Pointer = "/";

    /// <summary>Whether a property of that name holds a state.</summary>
    internal static bool Names(string property)
    {
        string normalized = ValueField.Normalized(property);
        return Endings.Any(ending => normalized.EndsWith(ending, StringComparison.Ordinal));
    }

    public string Name() => Field.Name;

    public ValueList<string> States() => Field.Values;

    /// <summary>Whether the success body of the operation holds it.</summary>
    internal bool HeldBy(WorkflowOperation operation) => operation.Fields().Contains(Field);

    /// <summary>Whether it enumerates that state.</summary>
    internal bool Enumerates(string state) => Field.Values.Contains(state);

    /// <summary>The state the success body of the example answers, one it enumerates.</summary>
    internal string? StateOf(NamedExample example) =>
        example.Scalars.Body.GetValueOrDefault(Pointer + Field.Name) is { } state && Enumerates(state) ? state : null;
}
