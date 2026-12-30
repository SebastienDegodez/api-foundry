namespace Foundry.Domain.Catalogue;

/// <summary>How many values an example may still hold: a few input types that hold one another could ask for millions.</summary>
internal sealed class GraphQlAllowance(int left)
{
    private int left = left;

    /// <summary>Takes one value; refused once none is left.</summary>
    internal bool Takes() => left-- > 0;

    /// <summary>Whether a value was refused.</summary>
    internal bool IsExceeded() => left < 0;
}
