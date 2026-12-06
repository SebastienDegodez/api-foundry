using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// equivalence.partitions v1 over the partitions no scenario of story #12 declares (combinatorial economy): number and
/// boolean enumerations, an outside value already enumerated, formats and patterns. Each value is written
/// <c>case=json:validity</c>. Port of EquivalencePartitionsV1Test.java.
/// </summary>
public sealed class EquivalencePartitionsV1Tests
{
    private static readonly Dictionary<string, (SchemaSpecification Field, string[] Expected)> Cases = new()
    {
        ["size S, M, L (PRD §8)"] = (Schemas.Enumerated("string", "\"S\"", "\"M\"", "\"L\""), ["M=\"M\":valid", "XL=\"XL\":invalid"]),
        ["outside value already enumerated"] = (Schemas.Enumerated("string", "\"XL\"", "\"L\""), ["L=\"L\":valid", "XXL=\"XXL\":invalid"]),
        ["numbers: the largest plus one"] = (Schemas.Enumerated("integer", "1", "5", "3"), ["5=5:valid", "6=6:invalid"]),
        ["decimals"] = (Schemas.Enumerated("number", "0.5", "-1.25"), ["-1.25=-1.25:valid", "1.5=1.5:invalid"]),
        ["booleans: no outside value"] = (Schemas.Enumerated("boolean", "true", "false"), ["false=false:valid"]),
        ["mixed values: no outside value"] = (Schemas.Enumerated("string", "\"a\"", "1"), ["1=1:valid"]),
        ["email with its example"] = (Schemas.WithExample("string", "email", "\"lea.durand@example.com\""),
            ["lea.durand@example.com=\"lea.durand@example.com\":valid", "not-an-email=\"not-an-email\":invalid"]),
        ["uuid without example"] = (Schemas.WithExample("string", "uuid", null), ["not-a-uuid=\"not-a-uuid\":invalid"]),
        ["date"] = (Schemas.WithExample("string", "date", null), ["2026-02-30=\"2026-02-30\":invalid"]),
        ["date-time"] = (Schemas.WithExample("string", "date-time", null), ["2026-02-30T25:00:00Z=\"2026-02-30T25:00:00Z\":invalid"]),
        ["unsupported format"] = (Schemas.WithExample("string", "iban", "\"FR76\""), []),
        ["pattern with a matching example"] = (Schemas.Patterned("^[A-Z]{2}$", "\"FR\""), ["FR=\"FR\":valid", "-=\"-\":invalid"]),
        ["first candidate matching"] = (Schemas.Patterned("^-$", null), ["0=\"0\":invalid"]),
        ["example not matching"] = (Schemas.Patterned("^[0-9]+$", "\"abc\""), ["-=\"-\":invalid"]),
        ["number example"] = (Schemas.Patterned("^[0-9]+$", "12"), ["-=\"-\":invalid"]),
        ["every candidate matching"] = (Schemas.Patterned(".*", "\"anything\""), ["anything=\"anything\":valid"]),
        ["unreadable pattern"] = (Schemas.Patterned("[", "\"x\""), []),
        ["nothing to partition"] = (Schemas.Scalar("string"), []),
    };

    private readonly EquivalencePartitionsV1 algorithm = new();

    public static TheoryData<string> Partitions => [.. Cases.Keys];

    [Theory]
    [MemberData(nameof(Partitions))]
    public void DesignsOneRepresentativePerPartition(string partition)
    {
        var (field, expected) = Cases[partition];
        Assert.Equal(
            expected,
            algorithm.Values(field).Select(value => value.CaseName + "=" + value.Value().Json + ":" + (value.Valid() ? "valid" : "invalid")));
    }
}
