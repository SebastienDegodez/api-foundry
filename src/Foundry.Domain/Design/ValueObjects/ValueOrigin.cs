using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Where a value came from (E1.8): its rank in PRD §9 and its source as text, <c>contract</c>, the team dictionary that
/// gave it (<c>dictionary pastry-names.csv</c>), the promoted memory file that gave it (<c>memory customers.yaml</c>), the
/// versioned algorithm that generated it (<c>generators.format v1</c>, E1.12), or the technique that set it on the field it
/// varies (<c>technique boundary.values v1</c>, E1.2), or the AI that filled a gap (<c>ai copilot-cli gpt-4.1</c>, E4.5),
/// naming the skill it applied (<c>ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2</c>, E4.1), or the observed
/// call it was copied from (<c>traffic</c>, or <c>traffic masked</c> for a masked value left to complete, E2.3, E2.15), or
/// the Problem Details body of an error the contract leaves without a schema of its own (<c>problem details</c>, #625).
/// </summary>
public sealed record ValueOrigin(ValueRank Rank, string Source)
{
    private static readonly ValueOrigin ContractOrigin = new(ValueRank.Contract, "contract");
    private static readonly ValueOrigin MicrocksExpressionOrigin = new(ValueRank.Technique, "microcks expression");
    private static readonly ValueOrigin DispatchKeyOrigin = new(ValueRank.Generators, "dispatch key");
    private static readonly ValueOrigin ObservedOrigin = new(ValueRank.Technique, "traffic");
    private static readonly ValueOrigin MaskedOrigin = new(ValueRank.Technique, "traffic masked");
    private static readonly ValueOrigin ProblemDetailsOrigin = new(ValueRank.Generators, "problem details");

    /// <summary>
    /// Whether the team gives the value: a scenario's row (rank 2), a dictionary (rank 3) or the memory it promoted (rank 4).
    /// </summary>
    internal bool IsGivenByTheTeam() => Rank is ValueRank.Gherkin or ValueRank.Dictionary or ValueRank.Memory;

    /// <summary>A value the contract declares.</summary>
    public static ValueOrigin Contract() => ContractOrigin;

    /// <summary>A value a team dictionary of rank 3 gave: <c>dictionary &lt;file&gt;</c>.</summary>
    public static ValueOrigin Dictionary(string file) => new(ValueRank.Dictionary, "dictionary " + file);

    /// <summary>A value the promoted memory of rank 4 gave: <c>memory &lt;file&gt;</c>, a file of <c>.foundry/memory/</c> (E4.2).</summary>
    public static ValueOrigin Memory(string file) => new(ValueRank.Memory, "memory " + file);

    /// <summary>
    /// The value a technique sets on the field it varies: <c>technique &lt;algorithm&gt; v&lt;version&gt;</c>, or
    /// <c>technique &lt;code&gt;</c> for a technique without algorithm.
    /// </summary>
    internal static ValueOrigin SetBy(ExampleLabel label) =>
        new(ValueRank.Technique, "technique " + (label.Algorithm()?.Text() ?? label.Technique.Text));

    /// <summary>
    /// A Microcks expression written in place of a field that changes at every observed call (<c>{{ uuid() }}</c>): Microcks
    /// evaluates it each time it serves the example (E2.14). It is no rank of PRD §9: like a technique's value, it is set on
    /// the field, not resolved.
    /// </summary>
    internal static ValueOrigin MicrocksExpression() => MicrocksExpressionOrigin;

    /// <summary>A value the AI of rank 6 proposed for a gap: <c>ai &lt;provider&gt; &lt;model&gt;</c> (E4.5, §11 Audit).</summary>
    public static ValueOrigin SuggestedBy(AiProvider provider, string model) =>
        new(ValueRank.Ai, "ai " + provider.Identifier + " " + model);

    /// <summary>
    /// A value the AI of rank 6 proposed for a gap by applying a skill of the company or of the team:
    /// <c>ai &lt;provider&gt; &lt;model&gt; skill &lt;citation&gt;</c>, the citation <c>&lt;name&gt;@&lt;commit&gt;</c> (E4.1, §11 Audit).
    /// </summary>
    public static ValueOrigin SuggestedBy(AiProvider provider, string model, string skill) =>
        new(ValueRank.Ai, SuggestedBy(provider, model).Source + " skill " + skill);

    /// <summary>The value the Gherkin of rank 2 gave: <c>gherkin &lt;scenario reference&gt;</c> (E1.3).</summary>
    internal static ValueOrigin Gherkin(ScenarioReference scenario) => new(ValueRank.Gherkin, "gherkin " + scenario.Text());

    /// <summary>A path parameter numbered so that each example of an operation has its own dispatch key: <c>dispatch key</c> (E1.12).</summary>
    internal static ValueOrigin DispatchKey() => DispatchKeyOrigin;

    /// <summary>
    /// A value copied from an observed call, as the sender sent it: <c>traffic</c> (E2.3, E2.16). Like a technique's value
    /// it is set, not resolved: no rank of PRD §9 gave it.
    /// </summary>
    internal static ValueOrigin Observed() => ObservedOrigin;

    /// <summary>
    /// A body value the sender masked and no rank of PRD §9 replaced, kept as received for a person to complete:
    /// <c>traffic masked</c> (E2.15).
    /// </summary>
    internal static ValueOrigin Masked() => MaskedOrigin;

    /// <summary>
    /// A member of the RFC 9457 Problem Details body of an error the contract leaves without a schema of its own, deduced
    /// from the status and the request: <c>problem details</c> (#625).
    /// </summary>
    internal static ValueOrigin ProblemDetails() => ProblemDetailsOrigin;

    /// <summary>A value a deterministic generator of rank 5 produced.</summary>
    public static ValueOrigin GeneratedBy(AlgorithmReference algorithm) => new(ValueRank.Generators, algorithm.Text());
}
