using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The versioned algorithms Foundry runs, built once at start-up and never changed while it runs (E1.12): no two share
/// an identifier and a version (PRD §8).
/// </summary>
public sealed class AlgorithmCatalog
{
    private readonly OrderedDictionary<AlgorithmReference, DeclaredAlgorithm> algorithms;

    private AlgorithmCatalog(OrderedDictionary<AlgorithmReference, DeclaredAlgorithm> algorithms)
    {
        this.algorithms = algorithms;
    }

    /// <summary>
    /// The catalogue of the declared algorithms; refused with <see cref="DuplicateAlgorithmException"/>, naming both
    /// sources, when two share a reference.
    /// </summary>
    public static AlgorithmCatalog Of(IReadOnlyList<DeclaredAlgorithm> declared)
    {
        OrderedDictionary<AlgorithmReference, DeclaredAlgorithm> algorithms = [];
        foreach (DeclaredAlgorithm algorithm in declared)
        {
            Register(algorithms, algorithm);
        }

        return new AlgorithmCatalog(algorithms);
    }

    private static void Register(OrderedDictionary<AlgorithmReference, DeclaredAlgorithm> algorithms, DeclaredAlgorithm algorithm)
    {
        if (!algorithms.TryAdd(algorithm.Reference, algorithm))
        {
            throw new DuplicateAlgorithmException(algorithm.Reference, algorithms[algorithm.Reference].Source, algorithm.Source);
        }
    }

    /// <summary>The references of the catalogue, in declaration order.</summary>
    public IReadOnlyList<AlgorithmReference> Algorithms() => [.. algorithms.Keys];

    /// <summary>
    /// The designer of the selected techniques, in selection order, each technique once (E1.2); refused with
    /// <see cref="AlgorithmNotFoundException"/> when the algorithm of a selected technique is not declared.
    /// </summary>
    public ExampleDesigner DesignerFor(IReadOnlyList<Technique> techniques) =>
        new([.. techniques.Select(TechniqueFor).Distinct()]);

    /// <summary>
    /// The designer of the selected techniques the team left on (E1.12): a technique whose algorithm the team switched
    /// off is not run and produces no example; the others as <see cref="DesignerFor(IReadOnlyList{Technique})"/>.
    /// </summary>
    public ExampleDesigner DesignerFor(IReadOnlyList<Technique> techniques, DisabledAlgorithms disabled) =>
        DesignerFor([.. techniques.Except(LeftOut(techniques, disabled))]);

    /// <summary>The selected techniques the team switched off (E1.12), in selection order, each once.</summary>
    public static IReadOnlyList<Technique> LeftOut(IReadOnlyList<Technique> techniques, DisabledAlgorithms disabled) =>
        [.. techniques.Where(technique => technique.Algorithm() is { } algorithm && disabled.Disables(algorithm)).Distinct()];

    /// <summary>
    /// The technique of a code: a catalogue technique runs its algorithm, the others run none; refused with
    /// <see cref="AlgorithmNotFoundException"/> when its algorithm is not declared, with
    /// <see cref="TechniqueNotSupportedException"/> for <c>gherkin</c>, which the scenarios run (E1.3), for
    /// <c>traffic</c>, which the exchanges run (E2.3), and for <c>arazzo</c>, which the steps of an existing workflow
    /// run (E3.8).
    /// </summary>
    public IExampleTechnique TechniqueFor(Technique technique)
    {
        if (technique == Technique.Nominal)
        {
            return new NominalExampleDesigner();
        }

        if (technique == Technique.DeclaredError || technique == Technique.ConstraintNegative)
        {
            return new DeclaredErrorDesigner();
        }

        if (technique == Technique.BoundaryValues || technique == Technique.EquivalencePartitions)
        {
            return new ConstraintExampleDesigner(ExampleLabel.Of(technique), Algorithm(technique.Algorithm()!));
        }

        return technique == Technique.StateTransitions
            ? new StateExampleDesigner()
            : throw new TechniqueNotSupportedException(technique.Text);
    }

    private IDesignAlgorithm Algorithm(AlgorithmReference reference) =>
        algorithms.TryGetValue(reference, out DeclaredAlgorithm? declared)
            ? declared.Algorithm
            : throw new AlgorithmNotFoundException(reference);
}
