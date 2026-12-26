using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The name a type of a generated client bears when the one of its schema is withheld (FR-604, NFR-07): that of its place, made
/// of what the partner reads anyway, the operation and its part, or the schema that holds it, then the fields down to it
/// (<c>Schema_RefundsCreateResponse201</c>, <c>Schema_Refund_Owner</c>). It says nothing of the name it stands for.
/// </summary>
public static partial class ClientTypeName
{
    private const string Start = "Schema";

    /// <summary>The longest name: a client writes a file by type, and some systems refuse a long path.</summary>
    private const int Longest = 100;
    private const int PrintLength = 8;

    /// <summary>The name of the place these words tell, by these fields. Of one too long, the end stays, which tells the most, after a print of the whole, which tells it from another place.</summary>
    public static string OfPlace(string holder, string fields)
    {
        var under = Words(fields.Replace("[]", " item", StringComparison.Ordinal).Replace("*", "value", StringComparison.Ordinal));
        var name = Start + "_" + Words(holder) + (under.Length > 0 ? "_" + under : string.Empty);
        return name.Length > Longest ? Cut(name) : name;
    }

    private static string Cut(string name)
    {
        var start = Start + "_" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(name)))[..PrintLength] + "_";
        return start + name[^(Longest - start.Length)..];
    }

    /// <summary>The letters by which a generator tells two types apart: Kiota writes <c>refund-item</c> and <c>RefundItem</c> in one file.</summary>
    public static string AsRead(string name) => Words(name).ToLowerInvariant();

    /// <summary>Whether a schema may lend its name to a type: a name of a component that is never one of a place.</summary>
    public static bool IsOfASchema(string name) => ComponentName().IsMatch(name) && !AsRead(name).StartsWith(Start, StringComparison.OrdinalIgnoreCase);

    /// <summary>The words of a text without their accents, each with a capital, one after the other: <c>refunds.create body</c> gives <c>RefundsCreateBody</c>.</summary>
    private static string Words(string text) =>
        string.Concat(Word().Matches(Unaccented.Of(text)).Select(word => char.ToUpperInvariant(word.Value[0]) + word.Value[1..]));

    [GeneratedRegex(@"\A[A-Za-z0-9._-]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex ComponentName();

    [GeneratedRegex("[A-Za-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex Word();
}
