using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A scenario of a feature file as Test design reads it (E1.3): its heading, its reference, its name and the operation its
/// <c>@operation:VERB_/path</c> tag names if any, and its outline, its step texts (its background's apart) and the rows of
/// its <c>Examples</c> tables.
/// </summary>
public sealed record Scenario(ScenarioHeading Heading, ScenarioOutline Outline)
{
    private const string OperationTagPrefix = "@operation:";

    public Scenario(ScenarioReference reference, string name, OperationKey? taggedOperation, IEnumerable<string> steps, ScenarioRows rows)
        : this(reference, name, taggedOperation, new ScenarioSteps([], steps), rows)
    {
    }

    public Scenario(ScenarioReference reference, string name, OperationKey? taggedOperation, ScenarioSteps steps, ScenarioRows rows)
        : this(new ScenarioHeading(new ScenarioTitle(reference, name), taggedOperation), new ScenarioOutline(steps, rows))
    {
    }

    /// <summary>
    /// The scenario of this name in this feature, with its tags as written (<c>@operation:GET_/pastry/{name}</c>), its
    /// steps and its rows.
    /// </summary>
    public static Scenario Of(string feature, string name, IEnumerable<string> tags, IEnumerable<string> steps, ScenarioRows rows) =>
        Of(feature, name, tags, new ScenarioSteps([], steps), rows);

    /// <summary>
    /// The scenario of this name in this feature, with its tags, the steps of the background it inherits apart from its
    /// own, and its rows.
    /// </summary>
    public static Scenario Of(string feature, string name, IEnumerable<string> tags, ScenarioSteps steps, ScenarioRows rows) =>
        new(ScenarioReference.Of(feature, name), name, OperationTag(tags), steps, rows);

    public ScenarioReference Reference() => Heading.Reference();

    /// <summary>The operation its <c>@operation:</c> tag names, if any.</summary>
    public OperationKey? TaggedOperation() => Heading.TaggedOperation;

    /// <summary>Its own steps, without those of its background: what links it to an operation (E1.3).</summary>
    public IReadOnlyList<string> Steps() => Outline.Steps.Own;

    /// <summary>The steps it runs: those of its background (the feature's, then its rule's), then its own (E3.1).</summary>
    public IReadOnlyList<string> Run() => Outline.Steps.Run();

    public ScenarioRows Rows() => Outline.Rows;

    /// <summary>The first <c>@operation:</c> tag: its verb and path, joined by <c>_</c>.</summary>
    private static OperationKey? OperationTag(IEnumerable<string> tags) =>
        tags.Where(tag => tag.StartsWith(OperationTagPrefix, StringComparison.Ordinal))
            .Select(tag => new OperationKey(FirstUnderscoreAsSpace(tag[OperationTagPrefix.Length..])))
            .FirstOrDefault();

    private static string FirstUnderscoreAsSpace(string text)
    {
        var index = text.IndexOf('_', StringComparison.Ordinal);
        return index < 0 ? text : text[..index] + " " + text[(index + 1)..];
    }
}
