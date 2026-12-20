using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The requests Test design reads in the messages Microcks imported (EP-001-S08): Microcks names each operation of a REST
/// service by its verb and its path template; a name without them, which the scenarios never meet, gives no request
/// rather than a wrong one.
/// </summary>
public sealed class ImportedExampleRequestsOfDesignTest
{
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");

    [Fact]
    public async Task An_operation_Microcks_names_without_a_verb_and_a_path_gives_no_request()
    {
        var microcks = new MicrocksExampleMessages();
        microcks.Import(Payments, Message("refunds.create", "sans-verbe"));
        microcks.Import(Payments, Message("POST /refunds", "partiel"));

        var requests = await new ImportedExampleRequestsOfDesign(microcks).RequestsOfAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal([("partiel", "POST", "/refunds")], requests.Select(request => (request.Example, request.Method, request.Path)));
    }

    private static ImportedExampleMessage Message(string operation, string example) =>
        new(operation, example, ExampleRequestParameters.Of([]), new Dictionary<string, string>(), string.Empty)
        {
            ResponseStatus = string.Empty,
            ResponseBody = string.Empty,
        };
}
