using Foundry.Domain.SharedKernel;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// What the AI is asked about one operation (E1.7): the operation, and the SHA-256 of its gaps as they are asked,
/// each one's path, name and schema (<see cref="SchemaSpecification.Description"/>), in the order the design meets
/// them, and what it is asked with (<see cref="AskedWith"/>: the model and the skills sent). The same contract, model
/// and skills give the same print; a change of the operation that changes what the AI would be asked about it, another
/// model or a changed skill changes its print.
/// </summary>
public sealed partial record OperationPrint
{
    private static readonly Encoding JavaUtf8 = Encoding.GetEncoding("utf-8", new EncoderReplacementFallback("?"), DecoderFallback.ReplacementFallback);

    /// <summary>The reason given when the digest is not a SHA-256 in lower-case hexadecimal.</summary>
    public const string NotSha256 = "operation-print-is-a-sha-256-in-lower-case-hexadecimal";

    public OperationPrint(OperationKey operation, string digest)
    {
        ArgumentNullException.ThrowIfNull(operation);
        Operation = operation;
        Digest = digest is not null && Sha256Text().IsMatch(digest) ? digest : throw new ArgumentException(NotSha256, nameof(digest));
    }

    public OperationKey Operation { get; }

    public string Digest { get; }

    /// <summary>The print of this operation, from the gaps of the design that are its own and what the AI is asked with.</summary>
    internal static OperationPrint Of(OperationKey operation, IReadOnlyList<ValueField> gaps, AskedWith askedWith)
    {
        var asked = string.Join(
            "\n",
            gaps.Where(gap => gap.Operation.Equals(operation))
                .Select(gap => gap.Path.Text + '\u0000' + gap.Name + '\u0000' + gap.Schema.Description()));
        return new OperationPrint(operation, Sha256(askedWith.Text() + '\u0001' + operation.Value + '\n' + asked));
    }

    /// <summary>The SHA-256 of the UTF-8 text; a lone surrogate is written <c>?</c> as Java's <c>getBytes(UTF_8)</c> writes it.</summary>
    internal static string Sha256(string text) => Convert.ToHexStringLower(SHA256.HashData(JavaUtf8.GetBytes(text)));

    [GeneratedRegex("\\A[0-9a-f]{64}\\z")]
    private static partial Regex Sha256Text();
}
