namespace Foundry.Domain.Catalogue;

/// <summary>A value of an enumeration, and the number by which it is sent.</summary>
public sealed record GrpcValue(GrpcNaming Naming, int Number)
{
    /// <summary>What a page writes around a value.</summary>
    private const int Wrapping = 80;

    /// <summary>The characters a page writes of it.</summary>
    internal long Weight() => Naming.Weight() + Wrapping;
}
