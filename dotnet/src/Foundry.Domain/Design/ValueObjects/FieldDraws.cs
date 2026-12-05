using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The draws of one field's value: keyed by the team's seed, the source (an algorithm, a team dictionary) and the
/// field (operation and path), so that the same seed gives the same value and fields do not share their draws (§11
/// Reproductibilité, E1.7).
/// </summary>
internal sealed class FieldDraws
{
    private readonly Seed seed;
    private readonly IDrawSource source;

    internal FieldDraws(Seed seed, IDrawSource source)
    {
        this.seed = seed;
        this.source = source;
    }

    internal IDraws Of(AlgorithmReference algorithm, ValueField field) => Of(algorithm.Text(), field);

    internal IDraws Of(string origin, ValueField field)
    {
        var subject = string.Join("\n", origin, field.Operation.Value, field.Path.Text);
        return source.DrawsFor(new DrawKey(seed, subject));
    }
}
