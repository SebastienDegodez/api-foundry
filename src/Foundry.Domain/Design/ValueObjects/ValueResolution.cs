using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The value resolution of PRD §9 for one generation (E1.8): the examples mode and one source per available rank,
/// asked in rank order; the first value wins, with its origin. Ranks 2, 3, 4 and 6 come with their stories, each as one
/// more source (<see cref="With"/>); the number <c>generators.format</c> only guesses (no maximum) is asked after rank 6
/// (<see cref="GuessedNumbers"/>). Within one design, each example of an operation takes its own path parameters
/// (<see cref="Renewed"/>).
/// </summary>
public sealed class ValueResolution
{
    private readonly CompositionRules rules;
    private readonly ValueChain chain;

    private ValueResolution(CompositionRules rules, ValueChain chain)
    {
        this.rules = rules;
        this.chain = chain;
    }

    /// <summary>
    /// The contract (rank 1) and <c>generators.format</c> v1 drawing, keyed by the team's seed, from the source of
    /// draws (rank 5), in this mode and language; a required property no rank resolves takes what
    /// <c>generators.required</c> v1 draws from the same seed, or is noted to complete (<see cref="RequiredValues"/>).
    /// </summary>
    public static ValueResolution Of(Seed seed, ExamplesMode mode, ValueLanguage language, IDrawSource draws) =>
        new(
            new CompositionRules(mode, new RequiredValues(seed, draws)),
            ValueChain.Of([new ContractValues(), new FormatGenerators(seed, language, draws), new GuessedNumbers(seed, draws)]));

    /// <summary>The same resolution with one more source, placed by its rank.</summary>
    public ValueResolution With(IValueSource source) => new(rules, chain.With(source));

    /// <summary>
    /// The same resolution for a new design: each example of an operation takes its own path parameters, the key
    /// Microcks dispatches on (PRD §5).
    /// </summary>
    internal ValueResolution Renewed() => new(rules, chain.Renewed());

    /// <summary>
    /// The same resolution for a trial design: the path parameter values it takes are its own until
    /// <see cref="Adopt"/> keeps them, so a design not kept takes none.
    /// </summary>
    internal ValueResolution Trial() => new(rules, chain.Trial());

    /// <summary>Keeps the path parameter values the trial design took.</summary>
    internal void Adopt(ValueResolution trial) => chain.Adopt(trial.chain);

    internal ResolvedValue? Resolve(ValueField field) => chain.Resolve(field);

    /// <summary>
    /// The value a technique set on a field, taken from the other examples of its operation when the field is a path
    /// parameter (PRD §5).
    /// </summary>
    internal void Take(ValueField field, ExampleValue value) => chain.Take(field, value);

    internal bool RequiredOnly() => rules.RequiredOnly();

    /// <summary>
    /// The value of a required property no rank resolved, in a response of <paramref name="status"/> (none for a request),
    /// recorded; none, the property noted to complete, when its contract gives none (<see cref="RequiredValues"/>).
    /// </summary>
    internal ExampleValue? Completed(ValueField field, string? status, ValueRecorder recorder) =>
        rules.Required.Completed(field, status, recorder);
}
