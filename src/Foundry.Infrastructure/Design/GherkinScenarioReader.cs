using Foundry.Application.Design;
using Foundry.Domain.Design;
using Gherkin;
using Ast = Gherkin.Ast;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Reads the scenarios of a feature document with Cucumber's Gherkin parser for .NET (PRD §18, NuGet <c>Gherkin</c>, Native
/// AOT safe: see <c>docs/architecture/aot-dependencies.md</c>). Anti-Corruption Layer: names, tags (the scenario's, then
/// its rule's, then the feature's, as Gherkin inherits them), step texts (its own, and apart the feature's, then the
/// rule's, <c>Background</c> steps) and <c>Examples</c> rows become Test design's <see cref="Scenario"/> values; no Gherkin
/// type leaves it. The document is only read. A document Gherkin cannot parse holds no scenario.
/// </summary>
internal sealed class GherkinScenarioReader : IScenarioReaderGateway
{
    private static IReadOnlyList<Scenario> Read(FeatureDocument feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        if (Parsed(feature.Content)?.Feature is not { } parsed)
        {
            return [];
        }

        var inherited = new Inherited([.. parsed.Tags], Background(parsed.Children));
        return [.. parsed.Children.SelectMany(child => Scenarios(feature.Path, child, inherited))];
    }

    private static Ast.GherkinDocument? Parsed(string content)
    {
        try
        {
            using var reader = new StringReader(content);
            return new Parser().Parse(reader);
        }
        catch (ParserException)
        {
            return null;
        }
    }

    /// <summary>The scenarios of a feature child: its own, or those of its rule, which inherit the rule's tags and background.</summary>
    private static IEnumerable<Scenario> Scenarios(string path, Ast.IHasLocation child, Inherited feature) => child switch
    {
        Ast.Scenario scenario => [Scenario(path, scenario, feature)],
        Ast.Rule rule => rule.Children.OfType<Ast.Scenario>().Select(scenario => Scenario(path, scenario, feature.Within(rule))),
        _ => [],
    };

    private static Scenario Scenario(string path, Ast.Scenario scenario, Inherited inherited) =>
        Domain.Design.Scenario.Of(
            path,
            scenario.Name ?? string.Empty,
            scenario.Tags.Concat(inherited.Tags).Select(tag => tag.Name),
            new ScenarioSteps(inherited.Steps, scenario.Steps.Select(step => step.Text)),
            new ScenarioRows(scenario.Examples.SelectMany(Rows)));

    private static List<string> Background(IEnumerable<Ast.IHasLocation> children) =>
        [.. children.OfType<Ast.Background>().SelectMany(background => background.Steps).Select(step => step.Text)];

    private static IEnumerable<IEnumerable<KeyValuePair<string, string>>> Rows(Ast.Examples examples)
    {
        var columns = examples.TableHeader is { } header ? Cells(header) : [];
        return (examples.TableBody ?? []).Select(row => Row(columns, Cells(row)));
    }

    /// <summary>A body row by column, as far as both go; a column named twice keeps its place and its last cell.</summary>
    private static OrderedDictionary<string, string> Row(List<string> columns, List<string> cells)
    {
        var row = new OrderedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (column, cell) in columns.Zip(cells))
        {
            row[column] = cell;
        }

        return row;
    }

    private static List<string> Cells(Ast.TableRow row) => [.. row.Cells.Select(cell => cell.Value)];

    /// <summary>What a scenario inherits from its rule and its feature: their tags, and the steps of their <c>Background</c>, the feature's first.</summary>
    private sealed record Inherited(IReadOnlyList<Ast.Tag> Tags, IReadOnlyList<string> Steps)
    {
        internal Inherited Within(Ast.Rule rule) =>
            new([.. rule.Tags.Concat(Tags)], [.. Steps.Concat(Background(rule.Children))]);
    }

    /// <summary>The scenarios of the feature document, parsed in memory, in file order.</summary>
    public ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken) => ValueTask.FromResult(Read(feature));
}
