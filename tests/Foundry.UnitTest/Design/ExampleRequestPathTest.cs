using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The path and the query string of the request of an example Microcks imported (EP-001-S08, FR-104): Microcks lists the
/// parameters of the path among those of the query; the path template of the operation takes those it names, escaped, and
/// the others make the query string. refunds.create has no path parameter: no scenario reaches this rule.
/// </summary>
public sealed class ExampleRequestPathTest
{
    [Theory]
    [InlineData("/refunds", "", "/refunds", "")]
    [InlineData("/payments/{paymentId}/capture", "paymentId=pay_31Fz9c", "/payments/pay_31Fz9c/capture", "")]
    [InlineData("/payments/{paymentId}/capture", "paymentId=pay_31Fz9c&mode=full", "/payments/pay_31Fz9c/capture", "mode=full")]
    [InlineData("/payments/{paymentId}", "paymentId=pay/../31 Fz", "/payments/pay%2F..%2F31%20Fz", "")]
    [InlineData("/refunds", "status=en attente&page=2", "/refunds", "status=en%20attente&page=2")]
    public void The_template_takes_the_parameters_it_names_and_the_others_make_the_query(string template, string given, string path, string query)
    {
        var parameters = ExampleRequestParameters.Of(
            given.Split('&', StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Split('=')).Select(pair => new ExampleRequestParameter(pair[0], pair[1])));

        var resolved = ExampleRequestPath.Of(new RequestPathTemplate(template), parameters);

        Assert.Equal((path, query), (resolved.Path, resolved.Query));
    }
}
