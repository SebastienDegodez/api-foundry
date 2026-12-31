using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A message of an operation: the operation as Microcks names it (<c>SUBSCRIBE orders/created</c>) and the name of the message,
/// unique within it; empty for a message the contract does not name.
/// </summary>
public sealed record MessageKey(OperationKey Operation, string Name)
{
    /// <summary>The key its values are drawn under: neither the order of the messages nor another message changes them (E1.7).</summary>
    internal OperationKey Drawn() => new(Joined(' ', Operation.Value, Name));

    /// <summary>The name of an example of the message: Microcks tells the message of an example by that name alone.</summary>
    internal ExampleName Example(string name) => new(Joined(' ', Name, name));

    /// <summary>Where a gap on that field is; the message alone when the field is empty.</summary>
    internal string Field(string field) => Joined('.', Name, field);

    private static string Joined(char separator, params string[] parts) => string.Join(separator, parts.Where(part => part.Length > 0));
}
