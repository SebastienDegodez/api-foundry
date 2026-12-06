using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamSpace;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The field a team learns a value for (E4.2): <c>customer.id</c>. Learned from a corrected path without its place in the
/// example (<c>request.body.</c>, <c>response.body.</c>, <c>request.parameters.</c>) nor its array indexes, so that
/// <c>response.body[0].customer.id</c> teaches <c>customer.id</c>. At most <see cref="Longest"/> characters, segments of
/// letters, digits, <c>_</c> and <c>-</c> separated by <c>.</c>: any other name is no field of the memory, so an untrusted
/// name is never learned nor found.
/// </summary>
public sealed partial record MemoryField
{
    internal const int Longest = 128;

    private static readonly string[] Places = ["request.parameters.", "request.body.", "response.body."];

    public MemoryField(string name)
    {
        Name = Fits(name) ? name : throw new ArgumentException("A memory field is a dotted name of at most " + Longest + " characters", nameof(name));
    }

    /// <summary>The dotted name of the field.</summary>
    public string Name { get; }

    /// <summary>The field of this name; none for a name out of shape or bounds.</summary>
    public static MemoryField? Named(string? name) => Fits(name) ? new MemoryField(name) : null;

    /// <summary>
    /// The field a correction at this path teaches; none for a path outside the request parameters, the request body and the
    /// response body properties.
    /// </summary>
    public static MemoryField? LearnedAt(string? path)
    {
        var bare = Indexes().Replace(path ?? "", "");
        return Places.Where(place => bare.StartsWith(place, StringComparison.Ordinal)).Select(place => Named(bare[place.Length..])).FirstOrDefault();
    }

    /// <summary>
    /// Whether the whole name, any of its segments, names a credential (<c>password.value</c>, <c>userPwd</c>,
    /// <c>privateKey</c>, <c>card.cvv</c>), as <see cref="CredentialName"/> reads it: nothing is learned for it (§11 Données).
    /// </summary>
    public bool NamesCredential() => new CredentialName(Name).IsCredential();

    /// <summary>Whether a memory file whose key is this text targets this field.</summary>
    public bool IsNamed(string? key) => PlainText.EqualsIgnoringCase(Name, PlainText.Strip(key ?? ""));

    /// <summary>
    /// The name of a file a promotion creates for it: <c>customer.id.yaml</c>, then numbered from the second one:
    /// <c>customer.id-2.yaml</c>.
    /// </summary>
    public DictionaryName FileName(int number) => new(Name + (number > 1 ? "-" + number : "") + ".yaml");

    private static bool Fits([NotNullWhen(true)] string? name) => name is not null && name.Length <= Longest && Shape().IsMatch(name);

    [GeneratedRegex(@"\A[A-Za-z0-9_-]+(?:\.[A-Za-z0-9_-]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Shape();

    [GeneratedRegex(@"\[[0-9]+]", RegexOptions.CultureInvariant)]
    private static partial Regex Indexes();
}
