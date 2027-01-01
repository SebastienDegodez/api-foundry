using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What a query selects at one place of its answer: fields, and fragments that hold for some types alone. Nothing where the answer is a scalar.</summary>
public sealed record AskedSelection(ValueList<SelectedField> Fields, ValueList<AskedFragment> Fragments)
{
    internal bool IsEmpty() => Fields.Count == 0 && Fragments.Count == 0;

    /// <summary>Whether the schema allows all of it on that type, whatever is answered: a server refuses the query otherwise. A
    /// fragment on a type it does not have holds for no object, and is left aside.</summary>
    internal bool Fits(string type, AnswerTypes types) => Fields.All(field => field.Fits(types.OfField(type, field.Name()), types))
        && Fragments.All(fragment => !types.IsObject(fragment.On ?? type) || fragment.Within.Fits(fragment.On ?? type, types));

    /// <summary>What reading one object may cost: the fields and the fragments written in it at any depth, a fragment once per fragment it is within.</summary>
    internal int Size(int depth = 1) => Fields.Sum(field => 1 + field.Within.Size()) + Fragments.Sum(fragment => depth + fragment.Within.Size(depth + 1));

    /// <summary>The fields asked of an object of that type, its fragments unfolded: one per name in the answer, as the server merges them.</summary>
    internal IEnumerable<SelectedField> Of(string type, AnswerTypes types) => Unfolded(fragment => types.Holds(fragment.On, type))
        .GroupBy(field => field.Field.Alias)
        .Select(Merged);

    /// <summary>
    /// The fields of an object of that type an example gives, one per name of the schema: the one asked without arguments first, as the query
    /// of an example gives none; the type of the object when nothing else is left to ask.
    /// </summary>
    internal IReadOnlyList<SelectedField> Kept(string type, AnswerTypes types)
    {
        var kept = Of(type, types).GroupBy(field => field.Name()).Select(same => same.OrderBy(field => field.Field.Called.Arguments.Count).First()).ToList();
        return kept.TrueForAll(field => field.TakesArguments()) ? [.. kept, SelectedField.TypeName] : kept;
    }

    /// <summary>The fields asked of an object of any type, one per name of the schema.</summary>
    internal IEnumerable<SelectedField> OfAny() => Unfolded(_ => true).GroupBy(field => field.Name()).Select(Merged);

    /// <summary>The names the answer may give the type of an object under.</summary>
    internal IEnumerable<string> TypeNames() => Unfolded(_ => true).Where(field => field.Name() == AnswerTypes.TypeName).Select(field => field.Field.Alias);

    /// <summary>A path within the answer, under the names of the schema; a rank in a list stays as it is. It stops at a name
    /// that stands for a field or another with the type of the object.</summary>
    internal IReadOnlyList<ExampleValue> Named(IReadOnlyList<ExampleValue> path)
    {
        var ranks = path.TakeWhile(step => step.IsNumber()).ToList();
        var within = path.Skip(ranks.Count).ToList();
        var named = Unfolded(_ => true).Where(field => within is [var first, ..] && first.IsText() && field.Field.Alias == first.Text()).ToList();
        return named.Select(field => field.Name()).Distinct().Count() == 1 ? [.. ranks, .. Merged(named).Named(within)] : ranks;
    }

    private static SelectedField Merged(IEnumerable<SelectedField> same) =>
        new(same.First().Field, new AskedSelection([.. same.SelectMany(field => field.Within.Fields)], [.. same.SelectMany(field => field.Within.Fragments)]));

    private IEnumerable<SelectedField> Unfolded(Func<AskedFragment, bool> holds) => Fields.Concat(Fragments.Where(holds).SelectMany(fragment => fragment.Within.Unfolded(holds)));
}
