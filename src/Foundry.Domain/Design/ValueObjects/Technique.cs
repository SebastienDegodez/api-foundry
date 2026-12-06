using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The technique that produced an example, and the code a person selects (E1.2): nominal, declared errors and the
/// negatives of their constraints (E1.17), boundary values, equivalence partitions. Each catalogue technique runs version
/// 1 of its algorithm until team configuration exists (E1.12). <c>declared-error</c> and <c>constraint-negative</c> select
/// the same technique: the declared error responses, the validation one receiving the negatives. <c>gherkin</c> is the
/// technique of the examples a linked Gherkin scenario produces (E1.3): no code selects it, the scenarios do.
/// <c>traffic</c> is the technique of the candidate examples observed traffic gives (E2.3): no code selects it either, the
/// received exchanges do; it runs <c>traffic.dedup v1</c>, one candidate per class of calls (E2.16). <c>arazzo</c> is the
/// technique of the examples Foundry designs for the steps of an existing Arazzo workflow (E3.8): no code selects it, the
/// workflow does.
/// </summary>
public sealed class Technique
{
    private readonly string text;
    private readonly AlgorithmReference? algorithm;

    private Technique(string text, AlgorithmReference? algorithm)
    {
        this.text = text;
        this.algorithm = algorithm;
    }

    public static Technique Nominal { get; } = new("nominal", null);

    public static Technique DeclaredError { get; } = new("declared-error", null);

    public static Technique ConstraintNegative { get; } = new("constraint-negative", null);

    public static Technique BoundaryValues { get; } = new("boundary-values", new AlgorithmReference("boundary.values", 1));

    public static Technique EquivalencePartitions { get; } = new("equivalence-partitions", new AlgorithmReference("equivalence.partitions", 1));

    public static Technique Gherkin { get; } = new("gherkin", null);

    public static Technique Traffic { get; } = new("traffic", new AlgorithmReference("traffic.dedup", 1));

    public static Technique StateTransitions { get; } = new("state-transitions", new AlgorithmReference("state.transitions", 1));

    public static Technique Arazzo { get; } = new("arazzo", null);

    /// <summary>Every technique, in the order of the catalogue.</summary>
    public static IReadOnlyList<Technique> Values { get; } =
        [Nominal, DeclaredError, ConstraintNegative, BoundaryValues, EquivalencePartitions, Gherkin, Traffic, StateTransitions, Arazzo];

    /// <summary>The technique's code, as the review shows it.</summary>
    public string Text => text;

    /// <summary>
    /// The techniques run when none is selected: nominal, then the declared errors and their negatives. Boundary values and
    /// partitions run only when selected.
    /// </summary>
    public static IReadOnlyList<Technique> Standard() => [Nominal, DeclaredError];

    /// <summary>The technique of that code; refused with <see cref="TechniqueNotSupportedException"/>.</summary>
    public static Technique WithText(string text) =>
        Values.FirstOrDefault(technique => technique.Selectable() && technique.text == text)
        ?? throw new TechniqueNotSupportedException(text);

    /// <summary>The algorithms a team can switch off: those of the switchable techniques.</summary>
    public static IReadOnlyList<AlgorithmReference> SwitchableAlgorithms() =>
        [.. Values.Where(technique => technique.Switchable()).Select(technique => technique.algorithm!)];

    /// <summary>
    /// Whether a team can switch the technique off by its algorithm: the techniques a person selects and that run one,
    /// boundary values, equivalence partitions and state transitions (E1.12). The traffic candidates are Foundry's reading
    /// of received exchanges, not a selection.
    /// </summary>
    public bool Switchable() => algorithm is not null && Selectable();

    /// <summary>The catalogue algorithm the technique runs, when it runs one; null otherwise.</summary>
    public AlgorithmReference? Algorithm() => algorithm;

    /// <summary>
    /// Whether a person selects it by its code: not <c>gherkin</c>, <c>traffic</c> nor <c>arazzo</c>, which scenarios,
    /// exchanges and workflows produce.
    /// </summary>
    private bool Selectable() => this != Gherkin && this != Traffic && this != Arazzo;
}
