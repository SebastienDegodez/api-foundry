using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The address of the request of an example Microcks imported (EP-001-S08): its path parameters replace their placeholders,
/// escaped as a segment, and its other parameters make its query string. Extracted: refunds.create, the one operation the
/// scenarios try, has no parameter (branch unreachable through the acceptance criteria).
/// </summary>
public sealed class ExampleAddressTest
{
    [Theory]
    [InlineData("POST /refunds", "", "/refunds", "")]
    [InlineData("POST /payments/{paymentId}/capture", "paymentId=pay_31Fz9c", "/payments/pay_31Fz9c/capture", "")]
    [InlineData("POST /payments/{paymentId}/capture", "paymentId=pay_31Fz9c;notify=true", "/payments/pay_31Fz9c/capture", "notify=true")]
    [InlineData("GET /refunds", "status=pending;page=2", "/refunds", "status=pending&page=2")]
    [InlineData("GET /files/{name}", "name=../a b", "/files/..%2Fa%20b", "")]
    [InlineData("GET /refunds", "q=a&b", "/refunds", "q=a%26b")]
    public void The_path_parameters_resolve_the_path_and_the_others_make_the_query(string operation, string parameters, string path, string query)
    {
        var given = parameters.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2)).Select(pair => KeyValuePair.Create(pair[0], pair[1])).ToList();

        Assert.Equal(new ExampleAddress(path, query), ExampleAddress.Of(new OperationKey(operation), given));
    }
}
