using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// .NET only: <see cref="Unaccented"/> stands for Java's <c>Normalizer.normalize(text, NFD).replaceAll("\\p{M}", "")</c>
/// (ScenarioReference, PersonNames), which the invariant globalization of the domain cannot run. This test project has
/// ICU, so every character of the BMP is checked against the .NET normalization. Each difference was measured against
/// the JDK 21 too (a dump of the whole BMP): the table never changes on a test's say, Java decides.
/// </summary>
public sealed class UnaccentedTests
{
    /// <summary>
    /// The characters the table answers differently from the NFD of .NET, all of them differences from Java as well:
    /// CJK compatibility ideographs whose canonical decomposition is a supplementary ideograph, which the table (one BMP
    /// character to one) leaves as they are, where Java and .NET write the surrogate pair (U+FA6C gives U+242EE).
    /// Known gaps, kept: no dictionary or scenario name writes them.
    /// </summary>
    private static readonly HashSet<char> DifferentFromJava = ['𤋮', '𢡊', '𢡄', '𣏕', '𥉉', '𥳐', '𧻓'];

    [Fact]
    public void EveryCharacterOfTheBmpLosesItsMarksAsTheNfdDoes()
    {
        var differences = Enumerable.Range(0, 0x10000)
            .Select(code => (char)code)
            .Where(character => !char.IsSurrogate(character) && character != '￾' && !DifferentFromJava.Contains(character))
            .Where(character => Unaccented.Of(character.ToString()) != Decomposed(character.ToString()))
            .Select(character => ((int)character).ToString("X4", CultureInfo.InvariantCulture))
            .ToList();

        Assert.Empty(differences);
    }

    [Theory]
    [InlineData('𤋮', "𤋮")]
    [InlineData('𢡊', "𢡊")]
    [InlineData('𢡄', "𢡄")]
    [InlineData('𣏕', "𣏕")]
    [InlineData('𥉉', "𥉉")]
    [InlineData('𥳐', "𥳐")]
    [InlineData('𧻓', "𧻓")]
    public void ACompatibilityIdeographDecomposingOutOfTheBmpIsKeptWhereJavaDecomposesIt(char ideograph, string java)
    {
        Assert.Equal(ideograph.ToString(), Unaccented.Of(ideograph.ToString()));
        Assert.Equal(java, Decomposed(ideograph.ToString()));
    }

    /// <summary>
    /// U+0897 ARABIC PEPET, a combining mark since Unicode 16: the table drops it with the marks .NET knows, where the
    /// JDK 21 (Unicode 15) does not know it as a mark and keeps it. A runtime difference, kept.
    /// </summary>
    [Fact]
    public void AMarkNewerThanJava21IsDroppedWhereJavaKeepsIt() => Assert.Equal("", Unaccented.Of("ࢗ"));

    private static string Decomposed(string text) => Regex.Replace(text.Normalize(NormalizationForm.FormD), @"\p{M}", "");
}
