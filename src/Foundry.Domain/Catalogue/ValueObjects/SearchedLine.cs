namespace Foundry.Domain.Catalogue;

/// <summary>A name an operation is found by, as its page writes it, and the name of its type.</summary>
internal sealed record SearchedLine(string Name, string Type)
{
    /// <summary>The characters both take.</summary>
    internal int Weight() => Name.Length + Type.Length;
}

/// <summary>The names an operation is found by: its own, then those its types open, each read only when it is its turn.</summary>
internal sealed record SearchedLines(IEnumerable<SearchedLine> Own, IEnumerable<SearchedLine> Opened);
