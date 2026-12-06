using Foundry.Domain.SharedKernel;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// Designs the examples the linked scenarios produce (E1.3): one per row of their <c>Examples</c> tables, one for a
/// scenario without table, technique <c>gherkin</c>, named after the scenario (and the row number for an outline),
/// suffixed <c>-2</c>, <c>-3</c> when that name is already given within the operation. Each example follows the value
/// resolution with the row and the step pattern's parameters added at rank 2 (PRD §9); a row value the request schema
/// rejects is noted <c>OutsideContract</c>; each example of an operation takes its own path parameters (PRD §5). Pure and
/// deterministic.
/// </summary>
public static partial class ScenarioExampleDesigner
{
    public static ExampleSet Design(RestContract contract, ScenarioCoverage coverage, ValueResolution resolution)
    {
        ExampleNames names = new();
        var design = resolution.Renewed();
        return new ExampleSet(
            coverage.Links
                .SelectMany(link => contract.Operation(link.Operation()) is { } operation ? Examples(operation, link, design, names) : [])
                .ToList());
    }

    private static IEnumerable<Example> Examples(ContractOperation operation, ScenarioLink link, ValueResolution resolution, ExampleNames names)
    {
        var name = link.Scenario().Reference().Name;
        var rows = link.Scenario().Rows().Rows;
        if (rows.Count == 0)
        {
            return Maybe(operation.ScenarioExample(names.Unique(operation.Operation, name), link.Trace(), Values(new OrderedDictionary<string, string>(), link), resolution));
        }

        return Enumerable.Range(0, rows.Count)
            .SelectMany(index => Maybe(operation.ScenarioExample(names.Unique(operation.Operation, name + "-" + (index + 1)), link.Trace(), Values(rows[index], link), resolution)));
    }

    private static IEnumerable<Example> Maybe(Example? example) => example is null ? [] : [example];

    /// <summary>
    /// The names already given within each operation: two scenarios of the same name, in two feature files or one, give
    /// <c>name</c> then <c>name-2</c>, as an operation holds one example per name.
    /// </summary>
    private sealed class ExampleNames
    {
        private readonly HashSet<string> given = [];

        internal string Unique(OperationKey operation, string name)
        {
            var candidate = name;
            for (var occurrence = 2; !given.Add(operation.Value + " " + candidate); occurrence++)
            {
                candidate = name + "-" + occurrence;
            }

            return candidate;
        }
    }

    /// <summary>The row's cells, then the pattern's parameters; a parameter written <c>&lt;column&gt;</c> takes that column of the row.</summary>
    private static OrderedDictionary<string, string> Values(IReadOnlyDictionary<string, string> row, ScenarioLink link)
    {
        var values = OrderedMaps.Copy(row);
        foreach (var captured in link.Captured())
        {
            values[captured.Key] = Cell(row, captured.Value);
        }

        return values;
    }

    private static string Cell(IReadOnlyDictionary<string, string> row, string text)
    {
        var placeholder = Placeholder().Match(text);
        return placeholder.Success && row.TryGetValue(placeholder.Groups[1].Value, out var cell) ? cell : text;
    }

    [GeneratedRegex("\\A<([^<>]+)>\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder();
}
