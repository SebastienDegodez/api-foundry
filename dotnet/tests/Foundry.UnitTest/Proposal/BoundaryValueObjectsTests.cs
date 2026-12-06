namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

/// <summary>
/// What the entry points read of the domain's value objects, apart from any use case: a coverage gap's parts, a
/// conformance finding's details and the findings of an edited value.
/// </summary>
public sealed class BoundaryValueObjectsTests
{
    [Fact]
    public void ACoverageGapTellsWhereAndWhy()
    {
        CoverageGap gap = new(new OperationKey("GET /pastry/{name}"), "response.body.price", new Provenance("nominal"), "NoExample");

        Assert.Equal(
            (new OperationKey("GET /pastry/{name}"), "response.body.price", new Provenance("nominal"), "NoExample"),
            (gap.Operation(), gap.Field(), gap.Provenance(), gap.Reason()));
    }

    [Fact]
    public void AConformanceDetailKeepsWhatItNamesAndNothingForWhatItDoesNot()
    {
        Assert.Equal(new ConformanceDetail(new FindingDetail("S, M, L"), new FindingDetail("email")), new ConformanceDetail("S, M, L", "email"));
        Assert.Equal(new ConformanceDetail(new FindingDetail(""), new FindingDetail("")), new ConformanceDetail((string?)null, null));
    }

    [Fact]
    public void TheFindingsOfAnEditedValueAreStreamedAsFound()
    {
        ConformanceFinding finding = new(ConformanceReason.OutOfEnum, new ConformanceDetail("S, M, L", null));

        Assert.Equal([finding], new ConformanceFindings([finding]).Stream());
    }

    [Fact]
    public void ProposedFilesEqualOnlyTheSameFiles()
    {
        ProposedFiles files = new([new ProposedFile("examples/a.yaml", "a")]);

        Assert.True(files.Equals(new ProposedFiles([new ProposedFile("examples/a.yaml", "a")])));
        Assert.False(files.Equals(new ProposedFiles([new ProposedFile("examples/a.yaml", "b")])));
        Assert.False(files.Equals(null));
    }

    [Fact]
    public void AContractChangeIsReadFromItsTextAndAnyOtherTextIsRefused()
    {
        Assert.Equal(ContractChange.Update, ContractChanges.WithText("update"));
        Assert.Throws<ArgumentException>(() => ContractChanges.WithText("merge"));
    }
}
