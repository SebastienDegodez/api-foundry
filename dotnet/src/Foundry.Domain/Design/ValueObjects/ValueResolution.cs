using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The value resolution of PRD §9 for one generation (E1.8): the examples mode and one source per available rank,
/// asked in rank order; the first value wins, with its origin. Ranks 2, 3, 4 and 6 come with their stories, each as one
/// more source (<see cref="With"/>); the number <c>generators.format</c> only guesses (no maximum) and the free text it
/// only guesses (no pattern, format or known name) are asked after rank 6 (<see cref="GuessedNumbers"/>,
/// <see cref="GuessedTexts"/>). Within one design, each example of an operation takes its own path parameters
/// (<see cref="Renewed"/>).
/// </summary>
public sealed class ValueResolution
{
    private readonly ExamplesMode mode;
    private readonly ValueChain chain;

    private ValueResolution(ExamplesMode mode, ValueChain chain)
    {
        this.mode = mode;
        this.chain = chain;
    }

    /// <summary>
    /// The contract (rank 1) and <c>generators.format</c> v1 drawing, keyed by the team's seed, from the source of
    /// draws (rank 5), in this mode and language.
    /// </summary>
    public static ValueResolution Of(Seed seed, ExamplesMode mode, ValueLanguage language, IDrawSource draws) =>
        new(mode, ValueChain.Of([new ContractValues(), new FormatGenerators(seed, language, draws), new GuessedNumbers(seed, draws), new GuessedTexts(seed, draws)]));

    /// <summary>The same resolution with one more source, placed by its rank.</summary>
    public ValueResolution With(IValueSource source) => new(mode, chain.With(source));

    /// <summary>
    /// The same resolution for a new design: each example of an operation takes its own path parameters, the key
    /// Microcks dispatches on (PRD §5).
    /// </summary>
    internal ValueResolution Renewed() => new(mode, chain.Renewed());

    /// <summary>
    /// The same resolution for a trial design: the path parameter values it takes are its own until
    /// <see cref="Adopt"/> keeps them, so a design not kept takes none.
    /// </summary>
    internal ValueResolution Trial() => new(mode, chain.Trial());

    /// <summary>Keeps the path parameter values the trial design took.</summary>
    internal void Adopt(ValueResolution trial) => chain.Adopt(trial.chain);

    internal ResolvedValue? Resolve(ValueField field) => chain.Resolve(field, _ => true);

    /// <summary>
    /// The value that replaces a value the sender masked: the first a source gives the field, but never a text only
    /// guessed (<see cref="GuessedTexts"/>), so that a masked free text is noted to complete, nothing invented (E2.15).
    /// </summary>
    internal ResolvedValue? Replacement(ValueField field) => chain.Resolve(field, source => source is not GuessedTexts);

    /// <summary>
    /// The value a technique set on a field, taken from the other examples of its operation when the field is a path
    /// parameter (PRD §5).
    /// </summary>
    internal void Take(ValueField field, ExampleValue value) => chain.Take(field, value);

    internal bool RequiredOnly() => mode == ExamplesMode.RequiredOnly;
}
