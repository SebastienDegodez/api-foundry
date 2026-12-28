using System.Globalization;
using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The name of the file of a sheet for an agent (P5.4), without its extension: the title of its operations, which the contract writes, in lower
/// case, without accents, words joined by <c>-</c> (« Moyens de paiement » gives <c>moyens-de-paiement</c>). It is a <see cref="Slug"/>, so
/// that no title leads out of the folder. Two titles may have one name (capitals, accents, punctuation, a long beginning): <see cref="AgentSheetNames"/>
/// sets them apart.
/// </summary>
public sealed record AgentSheetName(string Value)
{
    private const int Longest = 60;
    private const char Separator = '-';

    /// <summary>The name of a title without any letter or digit a file name keeps.</summary>
    private const string Untitled = "operations";

    public static AgentSheetName Of(string title)
    {
        var letters = title.Normalize(NormalizationForm.FormD).ToLowerInvariant().Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark);
        var words = string.Concat(letters.Select(character => char.IsAsciiLetterOrDigit(character) ? character : Separator)).Split(Separator, StringSplitOptions.RemoveEmptyEntries);
        var name = string.Join(Separator, words);
        return new AgentSheetName(name.Length == 0 ? Untitled : name[..Math.Min(name.Length, Longest)].TrimEnd(Separator));
    }

    /// <summary>This name, or the first of <c>name-2</c>, <c>name-3</c>… none of <paramref name="taken"/> is.</summary>
    internal AgentSheetName Apart(ValueList<AgentSheetName> taken) =>
        Enumerable.Range(2, taken.Count).Select(rank => new AgentSheetName(Value + Separator + rank.ToString(CultureInfo.InvariantCulture)))
            .Prepend(this).First(candidate => !taken.Contains(candidate));
}
