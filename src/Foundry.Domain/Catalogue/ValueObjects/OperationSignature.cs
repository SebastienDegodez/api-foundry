using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An operation of the contract in force as a person discovers it from the command line (FR-501): its name, and the fields of
/// its request they fill when they call it.
/// </summary>
public sealed record OperationSignature(OperationName Name, CallableFields Fields)
{
    /// <summary>Whether a call takes it: it has an <c>operationId</c> to be named by, and requires nothing a call never sends.</summary>
    public bool IsCallable() => Name.Identifier is not null && Fields.CanBeSent();

    /// <summary>The arguments of a call: the parameters of the path, which a person types in order, then the fields they name.</summary>
    public ValueList<OperationArgument> Arguments() => [.. new CallablePath(Name.Key.Value).Arguments(), .. Fields.Arguments()];

    /// <summary>Whether this argument is typed once per item: an array of plain values (<c>--tags a --tags b</c>).</summary>
    public bool IsRepeated(OperationArgument argument) => Fields.IsRepeated(argument.Spot);
}

/// <summary>An argument of an operation: where it goes, its name, and whether every call gives it.</summary>
public sealed record OperationArgument(CallableSpot Spot, bool Required);
