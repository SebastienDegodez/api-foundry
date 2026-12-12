using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// The codes the last reading of Microcks is kept with (FR-104): each import and each outcome reads back from its own code,
/// and a code none writes is refused as out of range.
/// </summary>
public sealed class MicrocksCodesTests
{
    [Theory]
    [InlineData(MicrocksImport.NotImported, "not-imported")]
    [InlineData(MicrocksImport.Imported, "imported")]
    [InlineData(MicrocksImport.NotYetInLaterVersion, "not-yet-in-later-version")]
    public void An_import_reads_back_from_its_code(MicrocksImport import, string code)
    {
        Assert.Equal(code, import.Text());
        Assert.Equal(import, MicrocksImports.WithText(code));
    }

    [Theory]
    [InlineData(TestOutcome.Passed, "passed")]
    [InlineData(TestOutcome.Failed, "failed")]
    public void An_outcome_reads_back_from_its_code(TestOutcome outcome, string code)
    {
        Assert.Equal(code, outcome.Text());
        Assert.Equal(outcome, TestOutcomes.WithText(code));
    }

    [Fact]
    public void A_code_no_import_writes_is_out_of_range() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => MicrocksImports.WithText("lost"));

    [Fact]
    public void A_code_no_outcome_writes_is_out_of_range() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => TestOutcomes.WithText("skipped"));
}
