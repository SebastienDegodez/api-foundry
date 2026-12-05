using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The number <c>generators.format</c> v1 only guesses: a <c>number</c> or <c>integer</c> without maximum, whose side
/// without bound spans one hundred steps from the other, or from 1 (<see cref="NumberValues"/>). Asked after rank 6
/// (<see cref="ValueRank.Guesses"/>), so that an AI the team space allows fills that gap first (E4.5); without AI answer
/// it is the value, the same as before, with the origin <c>generators.format v1</c> and the same draws.
/// </summary>
internal sealed class GuessedNumbers : IValueSource
{
    private static readonly ValueOrigin Origin = ValueOrigin.GeneratedBy(FormatGenerators.Algorithm);

    private readonly FieldDraws draws;

    internal GuessedNumbers(Seed seed, IDrawSource source)
    {
        draws = new FieldDraws(seed, source);
    }

    public ValueRank Rank => ValueRank.Guesses;

    public ResolvedValue? ValueOf(ValueField field)
    {
        var schema = field.Schema;
        if (schema.Range.Maximum is not null)
        {
            return null;
        }
        return NumberValues.Within(schema, draws.Of(FormatGenerators.Algorithm, field)) is { } json
            ? new ResolvedValue(new ExampleValue(json), Origin)
            : null;
    }
}
