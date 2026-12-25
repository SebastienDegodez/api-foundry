using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What an example answers and the kinds of origin of its values (<c>dictionary</c>), never a value (NFR-02).</summary>
public sealed record ExampleMaking(ExampleAnswer Answer, ValueList<string> Origins)
{
    /// <summary>
    /// The kinds of origin whose values an agent may read: neither the traffic (<c>traffic</c>, <c>masked</c>) nor what a team
    /// keeps for itself (<c>dictionary</c>, <c>memory</c>). A kind not listed here is closed until someone decides otherwise.
    /// </summary>
    private static readonly HashSet<string> OpenToAgents =
        ["contract", "technique", "dispatch", "gherkin", "arazzo", "reviewer", "generator", "expression", "ai", "ai-skill"];

    /// <summary>
    /// Whether an agent may read the values of the example (NFR-02): every one of them comes from an open origin; not when
    /// no origin is known, nor when the traffic observed gave the example.
    /// </summary>
    public bool IsReadableByAgents() => !Answer.Observed() && Origins.Count > 0 && Origins.All(OpenToAgents.Contains);
}
