using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a mask hides from the partners in an operation of an API (FR-602): the operation itself (<see cref="MaskedOperation"/>),
/// one of its fields (<see cref="MaskedField"/>) or one of its examples (<see cref="MaskedExample"/>). Named by the verb and
/// path of the operation, never by a version of the contract, so that a mask outlives the next version.
/// </summary>
public abstract record MaskedPart(OperationKey Operation)
{
    /// <summary>Whether it is the whole operation.</summary>
    internal virtual bool IsTheOperation => false;

    /// <summary>Whether it covers this field of its operation.</summary>
    internal virtual bool Covers(FieldSpot field) => false;

    /// <summary>Whether it covers this example of its operation.</summary>
    internal virtual bool Covers(string example) => false;
}

/// <summary>A whole operation: « methods.delete ».</summary>
public sealed record MaskedOperation(OperationKey Operation) : MaskedPart(Operation)
{
    internal override bool IsTheOperation => true;
}

/// <summary>
/// A field of an operation at one place, its request or one of its responses, and everything under it: « internalRiskScore de
/// payments.get (réponse 200) ».
/// </summary>
public sealed record MaskedField(OperationKey Operation, FieldSpot Field) : MaskedPart(Operation)
{
    internal override bool Covers(FieldSpot field) => Field.Holds(field);
}

/// <summary>An example of an operation, by its name.</summary>
public sealed record MaskedExample(OperationKey Operation, string Example) : MaskedPart(Operation)
{
    internal override bool Covers(string example) => Example == example;
}
