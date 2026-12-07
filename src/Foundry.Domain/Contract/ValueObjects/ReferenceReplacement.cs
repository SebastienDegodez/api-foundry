using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// A <c>$ref</c> replaced inside its own value (E1.9, E1.15): the reference as written
/// (<c>#/components/schemas/Adress</c> at line 24) and the pointer it becomes (<c>#/components/schemas/Address</c>).
/// </summary>
public sealed record ReferenceReplacement : IContractEdit
{
    /// <summary>The reason given when a replacement is blank or leaves the reference as it is.</summary>
    public const string MustChangeTheReference = "replacement-must-change-the-reference";

    public ReferenceReplacement(Reference reference, string corrected)
    {
        Reference = reference;
        Corrected = string.IsNullOrWhiteSpace(corrected) || corrected == reference.Target
            ? throw new ArgumentException(MustChangeTheReference, nameof(corrected))
            : corrected;
    }

    public Reference Reference { get; }

    public string Corrected { get; }

    /// <summary>The line of the contract where the edit applies, from 1.</summary>
    public Line Line() => Reference.Location.Line;
}
