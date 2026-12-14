using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.ArazzoExamples;

/// <summary>
/// Double of the <see cref="IArazzoReaderGateway"/> gateway: answers the workflow the scenario describes as a table,
/// whatever document is read. The bounded reading of a real document after the <c>arazzo-1.1</c> check is proven by the
/// infrastructure tests and the app ones.
/// </summary>
internal sealed class PreparedArazzo : IArazzoReaderGateway
{

    public ValueTask<WrittenWorkflows> ReadAsync(ArazzoDocument document, CancellationToken cancellationToken) => ValueTask.FromResult(Read(document));
    private WrittenWorkflows workflows = new([]);

    public string File { get; private set; } = string.Empty;

    public void Describe(string name, string workflowId, IReadOnlyList<IReadOnlyDictionary<string, string>> rows)
    {
        File = name;
        List<WrittenStep> steps = [];
        foreach (var row in rows)
        {
            steps.Add(new WrittenStep(
                row["étape"],
                new WrittenCall(
                    new WrittenOperation(row["opération"], null),
                    new WrittenExchange(
                        Pairs(row["paramètres"]),
                        new WrittenResults(Pairs(row["sorties"]), row.TryGetValue("critères", out var criterion) && !string.IsNullOrWhiteSpace(criterion) ? [criterion] : [])))));
        }
        workflows = new WrittenWorkflows([new WrittenWorkflow(workflowId, [.. steps])]);
    }

    /// <summary>The workflow described, repeated under the identifiers <c>flow-1</c> to <c>flow-count</c>.</summary>
    public void Repeat(int count)
    {
        var steps = workflows.Workflows[0].Steps;
        workflows = new WrittenWorkflows([.. Enumerable.Range(1, count).Select(index => new WrittenWorkflow("flow-" + index, steps))]);
    }

    public WrittenWorkflows Read(ArazzoDocument document) => workflows;

    /// <summary><c>orderId=$response.body#/id</c>, several separated by <c>;</c>.</summary>
    private static OrderedDictionary<string, string> Pairs(string? written)
    {
        OrderedDictionary<string, string> pairs = [];
        foreach (var pair in (written ?? string.Empty).Split(';').Select(text => text.Trim()).Where(text => text.Length > 0).Select(text => text.Split('=', 2)))
        {
            pairs[pair[0]] = pair[1];
        }
        return pairs;
    }
}
