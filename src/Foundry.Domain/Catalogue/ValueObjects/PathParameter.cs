using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A parameter of the path of an operation, and the indexer Kiota gives it; none when Kiota's is not known.</summary>
public sealed record PathParameter(string Name, KiotaIndexer? Indexer)
{
    /// <summary>The parameter of this name, of this type and this format in the contract.</summary>
    public static PathParameter Typed(string name, string? type, string? format) => new(name, KiotaIndexers.Of(type, format));

    /// <summary>The value written as its type; none for a text, or a value <see cref="KiotaIndexers"/> does not write.</summary>
    internal string? Written(string value) => Indexer is null or KiotaIndexer.Text ? null : Indexer.Value.Value(value);
}
