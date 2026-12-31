using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// boundary.values v1 over the bounds no scenario of story #12 declares (combinatorial economy): integer and exclusive
/// bounds, one bound alone, equal bounds, lengths. Each value is written <c>case=json:validity</c>.
/// </summary>
public sealed class BoundaryValuesV1Tests
{
    private static readonly Dictionary<string, (SchemaSpecification Field, string[] Expected)> Cases = new()
    {
        ["exclusive 0 and 100"] = (Schemas.Bounded("integer", Schemas.Exclusive("0"), Schemas.Exclusive("100")),
            ["1=1:valid", "0=0:invalid", "99=99:valid", "100=100:invalid"]),
        ["exclusive decimals"] = (Schemas.Bounded("number", Schemas.Exclusive("1.5"), Schemas.Exclusive("2.5")),
            ["1.6=1.6:valid", "1.5=1.5:invalid", "2.4=2.4:valid", "2.5=2.5:invalid"]),
        ["exclusive 0 and 1, one step apart: only the bounds, invalid"] = (Schemas.Bounded("number", Schemas.Exclusive("0"), Schemas.Exclusive("1")),
            ["0=0:invalid", "1=1:invalid"]),
        ["exclusive minimum 0 coarser than the maximum 0.5"] = (Schemas.Bounded("number", Schemas.Exclusive("0"), Schemas.Inclusive("0.5")),
            ["0=0:invalid", "0.5=0.5:valid", "0.6=0.6:invalid"]),
        ["maximum alone, written with an exponent"] = (Schemas.Bounded("number", null, Schemas.Inclusive("1E+2")),
            ["100=100:valid", "101=101:invalid"]),
        ["equal bounds appear once"] = (Schemas.Bounded("integer", Schemas.Inclusive("5"), Schemas.Inclusive("5")),
            ["5=5:valid", "4=4:invalid", "6=6:invalid"]),
        ["name 2 to 30 characters (PRD §8)"] = (Schemas.Lengths(2, 30),
        [
            "length 2=\"aa\":valid",
            "length 1=\"a\":invalid",
            "length 30=\"" + new string('a', 30) + "\":valid",
            "length 31=\"" + new string('a', 31) + "\":invalid",
        ]),
        ["no length below nothing"] = (Schemas.Lengths(0, null), ["length 0=\"\":valid"]),
        ["a length below nothing bounds nothing"] = (Schemas.Lengths(-1, 1), ["length 1=\"a\":valid", "length 2=\"aa\":invalid"]),
        ["a longest length below nothing neither"] = (Schemas.Lengths(1, -1), ["length 1=\"a\":valid", "length 0=\"\":invalid"]),
        ["no value for a length no example holds"] = (Schemas.Lengths(2_000_000_000, int.MaxValue), []),
        ["the other length keeps its values"] = (Schemas.Lengths(1, 100_001), ["length 1=\"a\":valid", "length 0=\"\":invalid"]),
        ["maxLength alone"] = (Schemas.Lengths(null, 1), ["length 1=\"a\":valid", "length 2=\"aa\":invalid"]),
    };

    private readonly BoundaryValuesV1 algorithm = new();

    public static TheoryData<string> Bounds => [.. Cases.Keys];

    [Theory]
    [MemberData(nameof(Bounds))]
    public void DesignsEachBoundAndTheValueJustOutside(string bound)
    {
        var (field, expected) = Cases[bound];
        Assert.Equal(
            expected,
            algorithm.Values(field).Select(value => value.CaseName + "=" + value.Value().Json + ":" + (value.Valid() ? "valid" : "invalid")));
    }

    [Fact]
    public void The_longest_text_designed_is_of_100_000_characters() =>
        Assert.Equal([100_002, 100_003], algorithm.Values(Schemas.Lengths(null, 100_000)).Select(value => value.Value().Json.Length));

    [Theory]
    [InlineData(100_001, null, true)]
    [InlineData(null, 100_001, true)]
    [InlineData(1, int.MaxValue, true)]
    [InlineData(100_000, 100_000, false)]
    [InlineData(-1, null, false)]
    [InlineData(null, null, false)]
    public void A_length_beyond_it_is_said_to_be_left_out(int? least, int? most, bool leftOut) => Assert.Equal(leftOut, algorithm.LeavesOut(Schemas.Lengths(least, most)));

    [Fact]
    public void An_algorithm_leaves_nothing_out_unless_it_says_so() =>
        Assert.False(((IDesignAlgorithm)new EquivalencePartitionsV1()).LeavesOut(Schemas.Lengths(100_001, null)));
}
