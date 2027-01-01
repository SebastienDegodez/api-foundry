using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Messages;

namespace Foundry.UnitTest.DecisionJournal;

/// <summary>The line of the decision log of the overview, for each thing the journal records.</summary>
public sealed class DecisionLinesTests
{
    public static TheoryData<VerdictKind, string> Lines => new MatrixTheoryData<VerdictKind, string>(Enum.GetValues<VerdictKind>(), ["en", "fr"]);

    [Theory]
    [MemberData(nameof(Lines))]
    public void Each_thing_journaled_has_its_line_in_each_language(VerdictKind kind, string language)
    {
        var decision = string.Concat(kind.ToString().Select((letter, index) => (index > 0 && char.IsUpper(letter) ? "_" : "") + char.ToLowerInvariant(letter)));

        Assert.Contains("nominal", MessageBundle.For(Language.PreferredAmong([language])).Required("ui.overview.log." + decision, "nominal"), StringComparison.Ordinal);
    }
}
