using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// A memory file revised by a promotion (E4.2): one more list item written like its last one, every other line kept
/// byte for byte; a new file holding one key and one item. Ported from MemoryTextTest (Java).
/// </summary>
public sealed class MemoryTextTests
{
    [Fact]
    public void ANewFileHoldsTheFieldAndTheValue()
    {
        Assert.Equal(new MemoryText("order.status:\n  - SOLD_OUT\n"), MemoryText.Created(LearnedValue.Named("order.status", "SOLD_OUT")!));
        Assert.Equal(new MemoryText("order.status:\n  - \"SOLD OUT\"\n"), MemoryText.Created(LearnedValue.Named("order.status", "SOLD OUT")!));
    }

    [Theory]
    [InlineData("customer.id:\n  - CUS-10001\n", "CUS-20931", "customer.id:\n  - CUS-10001\n  - CUS-20931\n")]
    [InlineData("# ids\ncustomer.id:\n- CUS-1\n\t-  CUS-2\n", "CUS-3", "# ids\ncustomer.id:\n- CUS-1\n\t-  CUS-2\n\t-  CUS-3\n")]
    public void TheValueIsAddedLikeTheLastItem(string current, string value, string revised) => AssertAdding(current, value, revised);

    [Theory]
    [InlineData("customer.id:\r\n  - CUS-1\r\n", "CUS-2", "customer.id:\r\n  - CUS-1\r\n  - CUS-2\r\n")]
    [InlineData("customer.id:\n  - CUS-1", "CUS-2", "customer.id:\n  - CUS-1\n  - CUS-2\n")]
    public void TheFileKeepsItsLineEndingAndALastLineWithoutOne(string current, string value, string revised) =>
        AssertAdding(current, value, revised);

    [Theory]
    [InlineData("", "CUS-2", "  - CUS-2\n")]
    [InlineData("# ids\n", "CUS-2", "# ids\n  - CUS-2\n")]
    public void AFileWithoutItemsTakesTheFirstItemShape(string current, string value, string revised) => AssertAdding(current, value, revised);

    /// <summary>A flow list gets the value at its end, every other byte kept.</summary>
    [Theory]
    [InlineData("customer.id: []\n", "CUS-2", "customer.id: [CUS-2]\n")]
    [InlineData("# ids\r\ncustomer.id: [CUS-1, \"a b\"]  \r\n", "CUS-2", "# ids\r\ncustomer.id: [CUS-1, \"a b\", CUS-2]  \r\n")]
    [InlineData("customer.id: [x]\n  - CUS-1\n", "CUS-2", "customer.id: [x]\n  - CUS-1\n  - CUS-2\n")]
    public void AFlowListGetsTheValueAtItsEnd(string current, string value, string revised) => AssertAdding(current, value, revised);

    [Theory]
    [InlineData("customer.id: [\n  CUS-1,\n  CUS-2\n]\n", "CUS-3", "customer.id: [\n  CUS-1,\n  CUS-2, CUS-3\n]\n")]
    [InlineData("customer.id: [\r\n  CUS-1,\r\n]\r\n", "CUS-3", "customer.id: [\r\n  CUS-1, CUS-3\r\n]\r\n")]
    [InlineData("customer.id: [\n]\n", "CUS-3", "customer.id: [CUS-3\n]\n")]
    public void AFlowListOverSeveralLinesGetsTheValueAtItsEnd(string current, string value, string revised) =>
        AssertAdding(current, value, revised);

    [Theory]
    [InlineData("customer.id: [\n  CUS-1, # legacy\n]\n", "CUS-3", "customer.id: [\n  CUS-1, CUS-3 # legacy\n]\n")]
    [InlineData("customer.id: [\n  CUS-1, # a\n  # b\n]\n", "CUS-3", "customer.id: [\n  CUS-1, CUS-3 # a\n  # b\n]\n")]
    [InlineData("customer.id: [ # none yet\n  ]\n", "CUS-3", "customer.id: [CUS-3 # none yet\n  ]\n")]
    public void AValueIsNeverWrittenInsideTheCommentsThatEndAFlowList(string current, string value, string revised) =>
        AssertAdding(current, value, revised);

    private static void AssertAdding(string current, string value, string revised) =>
        Assert.Equal(new MemoryText(revised), new MemoryText(current).Adding(new MemoryValue(value)));
}
