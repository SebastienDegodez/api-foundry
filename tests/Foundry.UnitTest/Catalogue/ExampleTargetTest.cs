using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The target of the request of an example (EP-001-S08, FR-104): the verb of its operation, its path resolved with the
/// parameters of the path the example gives, the other parameters in the query string, as Microcks lists them together.
/// refunds.create has no path parameter: payments.capture, which no acceptance criterion tries, pins the resolution.
/// </summary>
public sealed class ExampleTargetTest
{
    [Theory]
    [InlineData("POST /payments/{paymentId}/capture", "paymentId=pay_31Fz9c", "POST", "/payments/pay_31Fz9c/capture", "")]
    [InlineData("POST /payments/{paymentId}/capture", "paymentId=pay_31Fz9c;mode=full", "POST", "/payments/pay_31Fz9c/capture", "mode=full")]
    [InlineData("GET /accounts/{accountId}/payments/{paymentId}", "paymentId=pay 1/2;accountId=acc_7", "GET", "/accounts/acc_7/payments/pay%201%2F2", "")]
    [InlineData("GET /refunds", "status=pending;since=2027-01-05", "GET", "/refunds", "status=pending&since=2027-01-05")]
    [InlineData("GET /refunds", "note=a&b", "GET", "/refunds", "note=a%26b")]
    [InlineData("POST /refunds", "", "POST", "/refunds", "")]
    public void The_path_of_the_operation_is_resolved_with_the_parameters_of_its_path_and_the_others_go_to_the_query(
        string operation, string parameters, string method, string path, string query)
    {
        var target = ExampleTarget.Resolved(new OperationKey(operation), Parameters(parameters));

        Assert.Equal(new ExampleTarget(method, new RequestAddress(path, query)), target);
    }

    private static IEnumerable<RequestParameter> Parameters(string written) =>
        written.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Split('=', 2)).Select(pair => new RequestParameter(pair[0], pair[1]));
}
