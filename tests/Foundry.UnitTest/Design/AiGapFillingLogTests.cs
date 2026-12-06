using Foundry.Application.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// A refused skill's file as the log names it (E4.1, §11 Audit): a file name never forges a log line. Port of
/// AiGapFillingLogTest.java.
/// </summary>
public sealed class AiGapFillingLogTests
{
    [Fact]
    public void ControlCharactersAndLineSeparatorsOfAFileNameAreWrittenAsQuestionMarks()
    {
        Assert.Equal(
            ".foundry/skills/a?b?c?d?e?f/SKILL.md",
            Foundry.Application.Design.AiGapFilling.Printable(".foundry/skills/a\nb\rc\u001bd\u0085e\u2028f/SKILL.md"));
        Assert.Equal(
            ".foundry/skills/payments-iban-rules/SKILL.md",
            Foundry.Application.Design.AiGapFilling.Printable(".foundry/skills/payments-iban-rules/SKILL.md"));
    }
}
