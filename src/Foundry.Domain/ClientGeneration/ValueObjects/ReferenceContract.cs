namespace Foundry.Domain.ClientGeneration;

/// <summary>The reference contract a proof called, by its name in tests/Resources/reference, and how many verified examples it called.</summary>
public sealed record ReferenceContract
{
    public ReferenceContract(string name, int examples)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(examples);
        Name = name;
        Examples = examples;
    }

    public string Name { get; }

    public int Examples { get; }
}
