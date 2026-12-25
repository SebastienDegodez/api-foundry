using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What an example answers and the kinds of origin of its values (<c>dictionary</c>), never a value (NFR-02).</summary>
public sealed record ExampleMaking(ExampleAnswer Answer, ValueList<string> Origins)
{
    /// <summary>
    /// The kinds of origin whose values an agent may read: neither the traffic (<c>traffic</c>, <c>masked</c>), nor what a team
    /// keeps for itself (<c>dictionary</c>, <c>memory</c>, and <c>ai-skill</c>, whose values may repeat the text of a skill), nor
    /// the origins that hide where a value first came from: <c>arazzo</c> carries the one an earlier step answered,
    /// <c>dispatch</c> numbers another one, and either may come from a dictionary. A kind not listed here is closed until
    /// someone decides otherwise.
    /// </summary>
    private static readonly HashSet<string> OpenToAgents =
        ["contract", "technique", "gherkin", "reviewer", "generator", "expression", "ai"];

    /// <summary>
    /// Whether an agent may read the values of the example (NFR-02): every one of them comes from an open origin; not when
    /// no origin is known, nor when the traffic observed gave the example.
    /// </summary>
    public bool IsReadableByAgents() => AreReadableByAgents(Answer.Observed(), Origins);

    /// <summary>The same rule for values kept with their origins alone, those of the calls of a migration guide (<see cref="GuideValues"/>).</summary>
    internal static bool AreReadableByAgents(bool observed, IReadOnlyCollection<string> origins) =>
        !observed && origins.Count > 0 && origins.All(OpenToAgents.Contains);
}
