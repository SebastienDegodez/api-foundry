using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>
/// The indexer of each type and format of a parameter of a path, and the values it takes, read from the code the pinned Kiota
/// generates with and without <c>--exclude-backward-compatible</c>. A value is written only when the client sends the text of
/// the example, the one the mock answers. That the calls compile is proven with Kiota by SdkRepositoryProofTests.
/// </summary>
public sealed class KiotaIndexersTests
{
    private const string Uuid = "7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a";

    [Theory]
    [InlineData("string", null, "pay_31Fz9c", "\"pay_31Fz9c\"")]
    [InlineData("string", null, "42", "\"42\"")]
    [InlineData("string", "email", "a@acme.test", "\"a@acme.test\"")]
    [InlineData("string", "int64", "42", "\"42\"")]
    [InlineData("string", "uuid", Uuid, "Guid.Parse(\"" + Uuid + "\")")]
    [InlineData("string", "UUID", Uuid, "Guid.Parse(\"" + Uuid + "\")")]
    [InlineData(null, "uuid", Uuid, "Guid.Parse(\"" + Uuid + "\")")]
    [InlineData("string", "date", "2026-12-21", "new global::Microsoft.Kiota.Abstractions.Date(2026, 12, 21)")]
    [InlineData("string", "time", "10:05:00", "new global::Microsoft.Kiota.Abstractions.Time(10, 5, 0)")]
    [InlineData("integer", null, "-42", "-42")]
    [InlineData("integer", "int32", "2147483647", "2147483647")]
    [InlineData("integer", "int64", "2147483648", "2147483648")]
    [InlineData("number", "int32", "42", "42")]
    [InlineData("number", "int16", "42", "42")]
    [InlineData("number", "int64", "2147483648", "2147483648")]
    [InlineData("number", null, "12.5", "12.5D")]
    [InlineData("number", "double", "-3", "-3D")]
    [InlineData("number", "float", "0.1", "0.1F")]
    [InlineData("number", "decimal", "450.25", "450.25M")]
    [InlineData("boolean", null, "true", "true")]
    [InlineData("boolean", null, "false", "false")]
    public void A_value_is_written_as_the_indexer_takes_it(string? type, string? format, string example, string index) =>
        Assert.Equal(index, KiotaIndexers.Of(type, format)?.Value(example));

    [Theory]
    // Not a value of the type.
    [InlineData("string", "uuid", "pay_31Fz9c")]
    [InlineData("string", "date", "tomorrow")]
    [InlineData("string", "time", "noon")]
    [InlineData("integer", null, "pay_31Fz9c")]
    [InlineData("integer", null, "2147483648")]
    [InlineData("integer", "uint64", "2147483648")]
    [InlineData("integer", "int64", "9223372036854775808")]
    [InlineData("number", null, "twelve")]
    [InlineData("boolean", null, "yes")]
    // The client would send another text than the example: the mock would not answer.
    [InlineData("string", "uuid", "7B0A6C1E-3F52-4D18-9C40-1F2E3D4C5B6A")]
    [InlineData("string", "uuid", "7b0a6c1e3f524d189c401f2e3d4c5b6a")]
    [InlineData("string", "time", "10:05:00Z")]
    [InlineData("integer", null, "007")]
    [InlineData("number", null, "12.50")]
    [InlineData("number", null, "1E+21")]
    [InlineData("number", null, "NaN")]
    [InlineData("number", "float", "16777217")]
    [InlineData("number", "decimal", "450.250")]
    [InlineData("boolean", null, "True")]
    [InlineData("string", "date-time", "2026-12-21T10:05:00Z")]
    [InlineData("string", "duration", "PT5M")]
    // Kiota cannot send a byte or bytes in a path.
    [InlineData("string", "byte", "AQID")]
    [InlineData("string", "binary", "AQID")]
    [InlineData("string", "base64url", "AQID")]
    [InlineData("integer", "int8", "12")]
    [InlineData("number", "uint8", "12")]
    // The type of the indexer is not known for sure.
    [InlineData(null, "int64", "42")]
    public void A_value_that_is_not_safe_for_the_indexer_is_not_written(string? type, string? format, string example) =>
        Assert.Null(KiotaIndexers.Of(type, format)?.Value(example));
}
