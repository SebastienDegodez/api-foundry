using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The code each error status names (#615, <c>generators.required</c> v1): its reason phrase of RFC 9110 (429 of RFC 6585)
/// in upper snake case, for every entry of the table; none for a status that names no error or no single status.
/// </summary>
public sealed class ErrorCodesTests
{
    public static TheoryData<string, string> Codes => new()
    {
        { "400", "BAD_REQUEST" },
        { "401", "UNAUTHORIZED" },
        { "402", "PAYMENT_REQUIRED" },
        { "403", "FORBIDDEN" },
        { "404", "NOT_FOUND" },
        { "405", "METHOD_NOT_ALLOWED" },
        { "406", "NOT_ACCEPTABLE" },
        { "407", "PROXY_AUTHENTICATION_REQUIRED" },
        { "408", "REQUEST_TIMEOUT" },
        { "409", "CONFLICT" },
        { "410", "GONE" },
        { "411", "LENGTH_REQUIRED" },
        { "412", "PRECONDITION_FAILED" },
        { "413", "CONTENT_TOO_LARGE" },
        { "414", "URI_TOO_LONG" },
        { "415", "UNSUPPORTED_MEDIA_TYPE" },
        { "416", "RANGE_NOT_SATISFIABLE" },
        { "417", "EXPECTATION_FAILED" },
        { "421", "MISDIRECTED_REQUEST" },
        { "422", "UNPROCESSABLE_CONTENT" },
        { "426", "UPGRADE_REQUIRED" },
        { "429", "TOO_MANY_REQUESTS" },
        { "500", "INTERNAL_SERVER_ERROR" },
        { "501", "NOT_IMPLEMENTED" },
        { "502", "BAD_GATEWAY" },
        { "503", "SERVICE_UNAVAILABLE" },
        { "504", "GATEWAY_TIMEOUT" },
        { "505", "HTTP_VERSION_NOT_SUPPORTED" },
    };

    [Theory]
    [MemberData(nameof(Codes))]
    public void AnErrorStatusNamesItsCode(string status, string code) => Assert.Equal(code, ErrorCodes.Of(status));

    [Theory]
    [InlineData("200")]
    [InlineData("418")]
    [InlineData("4XX")]
    [InlineData("default")]
    public void AStatusThatNamesNoSingleErrorHasNoCode(string status) => Assert.Null(ErrorCodes.Of(status));
}
