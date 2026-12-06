using System.Globalization;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Xunit;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The name a path segment proposes, as the JDK writes it: the first letter of each word after the first is upper-cased with
/// <c>toUpperCase(Locale.ROOT)</c>, which writes <c>ŉ</c> as <c>ʼN</c>, <c>ß</c> as <c>SS</c>, <c>ﬁ</c> as <c>FI</c>, <c>ı</c> as
/// <c>I</c> and <c>ſ</c> as <c>S</c>. Inputs and expected outputs are the UTF-16 code units in hex, measured on the JDK from
/// random segments (the expected <c>004500520052</c> is the refusal the Java run printed as <c>ERR</c>).
/// </summary>
public sealed class ParameterNameCaseTests
{
    [Theory]
    [InlineData("002500430033002500410039017f00310031002301f0", "004500520052")]
    [InlineData("212a0075007301310025fb010058", "006b00750073013100460049007800490064")]
    [InlineData("00610023212a0078002b00df", "0061004b00780053005300490064")]
    [InlineData("0025003200420070006100720061006d00250032004201490131", "0070006100720061006d02bc004e013100490064")]
    [InlineData("0020002d005a002afb01", "007a0046004900490064")]
    [InlineData("00e9202201f0002f", "004500520052")]
    [InlineData("0073006800650073002500460030002500390046002500390038002500380030014900250046003000250039004600250039003800250038003000250045003200250038003200250041004324b6", "007300680065007302bc004e00490064")]
    [InlineData("d835dc00007b002a01f0", "004500520052")]
    [InlineData("01f000630068006500730076003100250046003000250039004600250039003800250038003000df", "01f00063006800650073007600310053005300490064")]
    [InlineData("017f007dfb010073007400610074007500730072006500640061006300740065006400660069006c00740065007200650064", "017f004600490073007400610074007500730072006500640061006300740065006400660069006c0074006500720065006400490064")]
    [InlineData("00480049004400440045004e20220149002b", "00680069006400640065006e02bc004e00490064")]
    [InlineData("0149002500460046002300df", "0149004600660053005300490064")]
    [InlineData("007800650073002d0131006900650073", "0078006500730049007900490064")]
    [InlineData("0073006800650073004b006300610072007400730061dc000131", "0073006800650073006b006300610072007400730061004900490064")]
    [InlineData("013100250046003000250039004600250039003800250038003001f00070006100720061006d0058002e", "004500520052")]
    [InlineData("002500430033d835dc00006900650073002f00df", "00630033d835dc000069006500730053005300490064")]
    [InlineData("017f24b601f000750073", "004500520052")]
    [InlineData("01c600620061007300690073002d217001490058", "01c60062006100730069007302bc004e007800490064")]
    [InlineData("00480049004400440045004e002801f0002500450044002500410030002500380030006100640064007200650073007300650073", "004500520052")]
    [InlineData("0025007a007a007d014900630061007400650067006f007200690065007300560032002e003101f0", "007a007a02bc004e00630061007400650067006f007200690065007300760032003101f000490064")]
    public void ProposedNameFollowsJavaUpperCase(string segmentHex, string expectedHex)
    {
        var segment = new PathSegment(Text(segmentHex));
        if (expectedHex == "004500520052")
        {
            Assert.Throws<PathPatternInvalidException>(() => ParameterName.After(segment));
            return;
        }
        Assert.Equal(Text(expectedHex), ParameterName.After(segment).Value);
    }

    [Theory]
    [InlineData("ŉ", "ʼN")]
    [InlineData("ß", "SS")]
    [InlineData("ﬁ", "FI")]
    [InlineData("ı", "I")]
    [InlineData("ſ", "S")]
    [InlineData("ǰ", "J̌")]
    [InlineData("straße", "STRASSE")]
    [InlineData("abc", "ABC")]
    [InlineData("", "")]
    public void UpperCaseRootWritesTheLettersJavaExpands(string text, string expected) =>
        Assert.Equal(expected, PlainText.UpperCaseRoot(text));

    private static string Text(string hex) =>
        string.Concat(Enumerable.Range(0, hex.Length / 4).Select(index => (char)int.Parse(hex.AsSpan(index * 4, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture)));
}
