using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Splitting a declared example into its members or elements, and writing a JSON string: branch_unreachable_via_AC of the
/// test plan. Port of JsonTextTest.java.
/// </summary>
public sealed class JsonTextTests
{
    [Fact]
    public void AnObjectGivesItsMembersInOrderEachAsJson()
    {
        var pastry = new ExampleValue(
            " { \"name\" : \"Mille, \\\"feuille\\\"\", \"price\":4.4, \"tags\":[\"a\",{\"b\":[1,2]}], "
                + "\"size\":{\"unit\":\"cm\"}, \"note\":null }");

        var members = JsonText.Members(pastry)!;

        Assert.Equal(["name", "price", "tags", "size", "note"], members.Keys);
        Assert.Equal(new ExampleValue("\"Mille, \\\"feuille\\\"\""), members["name"]);
        Assert.Equal(new ExampleValue("4.4"), members["price"]);
        Assert.Equal(new ExampleValue("[\"a\",{\"b\":[1,2]}]"), members["tags"]);
        Assert.Equal(new ExampleValue("{\"unit\":\"cm\"}"), members["size"]);
        Assert.Equal(new ExampleValue("null"), members["note"]);
    }

    [Fact]
    public void AMemberNameIsUnescaped()
    {
        var escaped = new ExampleValue(
            "{\"a\\\"b\":1,\"c\\\\d\":2,\"e\\nf\\tg\\rh\\bi\\fj\":3,\"\\u00e9t\\u00E9\":4,\"k\\/l\":5}");

        Assert.Equal(["a\"b", "c\\d", "e\nf\tg\rh\bi\fj", "été", "k/l"], JsonText.Members(escaped)!.Keys);
    }

    [Fact]
    public void AnArrayGivesItsElementsInOrder()
    {
        var pastries = new ExampleValue("[ {\"name\":\"a]b\"}, [1, 2], 3 , \"x,y\" ]");

        Assert.Equal(
            [new ExampleValue("{\"name\":\"a]b\"}"), new ExampleValue("[1, 2]"), new ExampleValue("3"), new ExampleValue("\"x,y\"")],
            JsonText.Elements(pastries));
    }

    [Fact]
    public void EmptyContainersHaveNoMemberAndNoElement()
    {
        Assert.Empty(JsonText.Members(new ExampleValue(" { } "))!);
        Assert.Empty(JsonText.Elements(new ExampleValue("[ ]"))!);
    }

    [Fact]
    public void AValueOfAnotherKindHasNoMemberOrElement()
    {
        Assert.Null(JsonText.Members(new ExampleValue("[1]")));
        Assert.Null(JsonText.Elements(new ExampleValue("{\"a\":1}")));
        Assert.Null(JsonText.Members(new ExampleValue("")));
    }

    [Fact]
    public void ATextIsQuotedWithItsQuotesBackslashesAndControlsEscaped()
    {
        Assert.Equal("\"Léa \\\"L\\\\D\\\" \\u000a\\u0009 ~\"", JsonText.Quoted("Léa \"L\\D\" \n\t ~"));
        Assert.Equal("\"\"", JsonText.Quoted(""));
    }
}
