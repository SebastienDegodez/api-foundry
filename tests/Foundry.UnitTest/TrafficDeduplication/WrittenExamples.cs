using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.TrafficDeduplication;

/// <summary>
/// The examples a proposal wrote, kept as the <see cref="IApiExamplesWriterGateway"/> port received them, and written as
/// one line per example with everything the APIExamples file would hold (operation, name, parameters, request body,
/// response status and body); the APIExamples YAML writer itself is proven by the infrastructure tests.
/// </summary>
internal sealed class WrittenExamples : IApiExamplesWriterGateway
{

    public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(Write(api, examples));
    private ExampleSet examples = new([]);

    public string Write(ApiIdentity api, ExampleSet written)
    {
        examples = written;
        return api.DisplayName() + "\n" + string.Join("\n", written.Stream().Select(Line));
    }

    /// <summary>The only example written for that operation.</summary>
    public Example Only(string operation) =>
        Assert.Single(examples.Stream(), example => example.Operation().Value == operation);

    /// <summary>The example written for that operation under that name.</summary>
    public Example Named(string operation, string name) =>
        Assert.Single(examples.Stream(), example => example.Operation().Value == operation && example.Name() == name);

    /// <summary>The value of that path parameter of the example, as JSON.</summary>
    public static string? Parameter(Example example, string name)
    {
        string? found = null;
        example.Request().Parameters.ForEach((parameter, value) => found = parameter == name ? value.Json : found);
        return found;
    }

    private static string Line(Example example)
    {
        var parameters = new List<string>();
        example.Request().Parameters.ForEach((name, value) => parameters.Add(name + "=" + value.Json));
        var response = example.Response();
        return string.Join(' ', example.Operation().Value, example.Name(), string.Join(',', parameters),
            example.Request().Body?.Json, response.Status, response.Payload?.Body?.Json);
    }
}
