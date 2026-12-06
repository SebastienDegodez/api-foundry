using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The name of a flow, or a name that binds one (E2.4, §14): a service name as observed (<c>api-pastry</c>), an API
/// name, a Microcks label or a mapping line. Names are compared by their <see cref="Key"/>, computed once, as
/// text: no pattern is ever run on an observed name (§11 Données).
/// </summary>
public sealed class FlowName
{
    private const char Separator = '-';

    private readonly string value;
    private readonly string key;

    public FlowName(string value)
    {
        this.value = value;
        this.key = KeyOf(value);
    }

    /// <summary>The name as given.</summary>
    public string Value => value;

    /// <summary>
    /// The name in lower case, every run of characters other than letters and digits read as one <c>-</c>: <c>API
    /// Pastry</c>, <c>API_Pastry</c> and <c>api-pastry</c> all read <c>api-pastry</c>.
    /// </summary>
    public string Key => key;

    /// <summary>Whether both names read the same key.</summary>
    public bool SameAs(FlowName other)
    {
        return key == other.key;
    }

    public override bool Equals(object? obj)
    {
        return obj is FlowName same && value == same.value;
    }

    public override int GetHashCode()
    {
        return StringComparer.Ordinal.GetHashCode(value);
    }

    public override string ToString()
    {
        return value;
    }

    /// <summary>Computed character by character.</summary>
    private static string KeyOf(string value)
    {
        StringBuilder key = new();
        foreach (Rune character in PlainText.LowerCaseRoot(PlainText.Strip(value)).EnumerateRunes())
        {
            Append(key, character);
        }

        return key.ToString();
    }

    private static void Append(StringBuilder key, Rune character)
    {
        if (Rune.IsLetterOrDigit(character))
        {
            key.Append(character.ToString());
            return;
        }

        if (key.Length == 0 || key[^1] != Separator)
        {
            key.Append(Separator);
        }
    }
}
