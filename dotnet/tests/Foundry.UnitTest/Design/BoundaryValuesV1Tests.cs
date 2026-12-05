using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// boundary.values v1 over the bounds no scenario of story #12 declares (combinatorial economy): integer and exclusive
/// bounds, one bound alone, equal bounds, lengths. Each value is written <c>case=json:validity</c>. Port of
/// BoundaryValuesV1Test.java.
/// </summary>
public sealed class BoundaryValuesV1Tests
{
    private static readonly Dictionary<string, (SchemaSpecification Field, string[] Expected)> Cases = new()
    {
        ["price 0.01 to 999.99 (PRD §8)"] = (Schemas.Bounded("number", Schemas.Inclusive("0.01"), Schemas.Inclusive("999.99")),
            ["0.01=0.01:valid", "0.00=0.00:invalid", "999.99=999.99:valid", "1000.00=1000.00:invalid"]),
        ["integer 1 to 10"] = (Schemas.Bounded("integer", Schemas.Inclusive("1"), Schemas.Inclusive("10")),
            ["1=1:valid", "0=0:invalid", "10=10:valid", "11=11:invalid"]),
        ["exclusive 0 and 100"] = (Schemas.Bounded("integer", Schemas.Exclusive("0"), Schemas.Exclusive("100")),
            ["1=1:valid", "0=0:invalid", "99=99:valid", "100=100:invalid"]),
        ["exclusive decimals"] = (Schemas.Bounded("number", Schemas.Exclusive("1.5"), Schemas.Exclusive("2.5")),
            ["1.6=1.6:valid", "1.5=1.5:invalid", "2.4=2.4:valid", "2.5=2.5:invalid"]),
        ["exclusive 0 and 1, one step apart: only the bounds, invalid"] = (Schemas.Bounded("number", Schemas.Exclusive("0"), Schemas.Exclusive("1")),
            ["0=0:invalid", "1=1:invalid"]),
        ["exclusive minimum 0 coarser than the maximum 0.5"] = (Schemas.Bounded("number", Schemas.Exclusive("0"), Schemas.Inclusive("0.5")),
            ["0=0:invalid", "0.5=0.5:valid", "0.6=0.6:invalid"]),
        ["minimum alone, negative"] = (Schemas.Bounded("integer", Schemas.Inclusive("-5"), null), ["-5=-5:valid", "-6=-6:invalid"]),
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
        ["maxLength alone"] = (Schemas.Lengths(null, 1), ["length 1=\"a\":valid", "length 2=\"aa\":invalid"]),
        ["no bound, no value"] = (Schemas.Scalar("integer"), []),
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
}
