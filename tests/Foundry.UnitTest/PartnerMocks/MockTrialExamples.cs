using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;

namespace Foundry.UnitTest.PartnerMocks;

/// <summary>
/// The 14 operations and the 12 examples of acme-payments of <c>tests/Resources/reference/partner-mocks/</c>, whose examples are
/// written as an APIExamples file of Microcks holds them: read here as the pass of the catalogue keeps them.
/// </summary>
internal static class MockTrialExamples
{
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "PartnerMocks", "reference");

    internal static string Contract(string version) => File.ReadAllText(Path.Combine(Folder, $"acme-payments-{version}.yaml"));

    internal static IReadOnlyList<ImportedExampleRequest> Requests { get; } =
        [.. JsonNode.Parse(File.ReadAllText(Path.Combine(Folder, "examples.json")))!.AsObject().SelectMany(operation => operation.Value!.AsObject().Select(example => Request(operation.Key, example.Key, example.Value!)))];

    private static ImportedExampleRequest Request(string operation, string name, JsonNode example)
    {
        var (method, path) = (operation.Split(' ')[0], operation.Split(' ')[1]);
        List<string> query = [];
        foreach (var (parameter, value) in example["request"]!["parameters"]?.AsObject() ?? [])
        {
            if (path.Contains("{" + parameter + "}", StringComparison.Ordinal))
            {
                path = path.Replace("{" + parameter + "}", value!.GetValue<string>(), StringComparison.Ordinal);
            }
            else
            {
                query.Add(parameter + "=" + Uri.EscapeDataString(value!.GetValue<string>()));
            }
        }

        return new ImportedExampleRequest(operation, name, method, path, string.Join('&', query), new Dictionary<string, string>(), example["request"]!["body"]?.ToJsonString() ?? string.Empty)
        {
            Response = new ImportedExampleResponse(example["response"]!["status"]!.GetValue<string>(), example["response"]!["body"]?.ToJsonString() ?? string.Empty),
        };
    }
}
