using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What every example and every coverage gap cites: the technique, for a catalogue technique its versioned algorithm (E1.2,
/// E1.12) and, for an example a Gherkin scenario produced, that scenario and how it was linked (E1.3).
/// </summary>
public sealed record ExampleLabel(Technique Technique, ScenarioTrace? Scenario)
{
    public static ExampleLabel Of(Technique technique) => new(technique, null);

    /// <summary>The label of an example the scenario produced: technique <c>gherkin</c>.</summary>
    internal static ExampleLabel Of(ScenarioTrace scenario) => new(Technique.Gherkin, scenario);

    /// <summary>The versioned algorithm of its technique, when it runs one (E1.12); null otherwise.</summary>
    public AlgorithmReference? Algorithm() => Technique.Algorithm();

    /// <summary>What names the examples of the label: the algorithm's identifier, else the technique's code.</summary>
    internal string Prefix() => Algorithm()?.Id ?? Technique.Text;
}
