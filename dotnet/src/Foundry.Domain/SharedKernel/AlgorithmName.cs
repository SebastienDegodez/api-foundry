namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The identifier of an algorithm without its version, as a team writes it in its <c>disabledAlgorithms</c>:
/// <c>boundary.values</c> (E1.12). Shared kernel.
/// </summary>
public sealed record AlgorithmName
{
    /// <summary>The reason given when an algorithm name is blank.</summary>
    public const string Blank = "blank-algorithm-name";

    public AlgorithmName(string value)
    {
        Value = PlainText.IsBlank(value) ? throw new ArgumentException(Blank, nameof(value)) : PlainText.Strip(value);
    }

    public string Value { get; }

    /// <summary>Whether this is the identifier of that algorithm, whatever its version.</summary>
    public bool Names(AlgorithmReference reference) => Value == reference.Id;
}
