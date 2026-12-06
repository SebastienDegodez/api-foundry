using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The text <c>generators.format</c> v1 only guesses: a free string, one that declares no pattern and no format and
/// whose name the v1 table does not know (<see cref="TextValues"/>), gets its name and four drawn digits
/// (<c>name-0427</c>), cut to its maxLength and completed with drawn letters up to its minLength. Asked after rank 6
/// (<see cref="ValueRank.Guesses"/>), like <see cref="GuessedNumbers"/>, so that an AI the team space allows fills that
/// gap first (E4.5); without AI answer it is the value, so the generation stays complete without AI (E1.8): a required
/// free string is never left out of an example. A minLength above <see cref="LongestText"/>, or above the maxLength,
/// gets no text. Only a body field is guessed: a path parameter no source values is named after itself (PRD §5,
/// <see cref="DispatchKeys"/>), and the contract model does not tell a required query or header parameter from an
/// optional one. A value the sender masked never takes a guessed text: it is noted to complete instead, nothing is
/// invented (E2.15, <see cref="ValueResolution.Replacement"/>).
/// </summary>
internal sealed class GuessedTexts : IValueSource
{
    /// <summary>The longest text guessed for an example.</summary>
    internal const int LongestText = 1000;

    private const string Letters = "abcdefghijklmnopqrstuvwxyz";
    private const string UnnamedField = "text";
    private static readonly ValueOrigin Origin = ValueOrigin.GeneratedBy(FormatGenerators.Algorithm);

    private readonly FieldDraws draws;

    internal GuessedTexts(Seed seed, IDrawSource source)
    {
        draws = new FieldDraws(seed, source);
    }

    public ValueRank Rank => ValueRank.Guesses;

    public ResolvedValue? ValueOf(ValueField field)
    {
        var schema = field.Schema;
        var free = !field.Path.IsParameter() && schema.IsScalar() && schema.IsText() && schema.Pattern is null && schema.Format is null;
        return free && Possible(schema.Length)
            ? new ResolvedValue(ExampleValue.OfText(Guess(field, schema.Length, draws.Of(FormatGenerators.Algorithm, field))), Origin)
            : null;
    }

    private static bool Possible(LengthRange length)
    {
        var least = length.Minimum ?? 0;
        return least <= LongestText && least <= (length.Maximum ?? int.MaxValue);
    }

    private static string Guess(ValueField field, LengthRange length, IDraws fieldDraws)
    {
        var name = field.NormalizedName();
        var guess = (name.Length > 0 ? name : UnnamedField) + "-" + fieldDraws.Below(10_000).ToString("D4", CultureInfo.InvariantCulture);
        var shortened = length.Maximum is { } most && guess.Length > most ? guess[..most].TrimEnd('-') : guess;
        var missing = Math.Max(0, (length.Minimum ?? 0) - shortened.Length);
        return shortened + string.Concat(Enumerable.Range(0, missing).Select(_ => Letters[fieldDraws.Below(Letters.Length)]));
    }
}
