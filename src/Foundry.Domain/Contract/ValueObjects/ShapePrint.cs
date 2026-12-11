using System.Security.Cryptography;
using System.Text;

namespace Foundry.Domain.Contract;

/// <summary>
/// The print of a contract's shape (FR-301, NFR-03): the SHA-256, in lower-case hexadecimal, of its <c>info.version</c>
/// and of the facts <c>diff.classifier v1</c> compares, in a canonical order, so that two texts that differ only by a
/// description, an example, a comment or the order of their keys have the same print, and a change of a fact a consumer
/// relies on, or of the version, changes it.
/// </summary>
public sealed record ShapePrint(string Digest)
{
    private const char Between = '\u0000';
    private const char Apart = '\u0001';

    /// <summary>The print of this shape.</summary>
    public static ShapePrint Of(ContractShape shape)
    {
        var facts = shape.Facts.Values.Select(Written).Order(StringComparer.Ordinal);
        return new ShapePrint(Sha256(shape.Version.Text + '\n' + string.Join('\n', facts)));
    }

    private static string Written(ShapeFact fact) =>
        string.Join(Between, fact.Place.Segments) + Apart + fact.Facet.Kind.Identifier + Apart + fact.Facet.Value;

    private static string Sha256(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
