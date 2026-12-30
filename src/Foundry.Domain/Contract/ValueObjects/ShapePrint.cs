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
    /// <summary>The print of this shape: the hash of its canonical text (<see cref="ContractShape.CanonicalText"/>).</summary>
    public static ShapePrint Of(ContractShape shape) => new(Sha256(shape.CanonicalText()));

    /// <summary>The print of a text whose shape is too large to be read: any change of the text changes it.</summary>
    public static ShapePrint OfText(string text) => new(Sha256(text));

    private static string Sha256(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
