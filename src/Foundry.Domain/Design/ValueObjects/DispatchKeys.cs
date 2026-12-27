using System.Globalization;

namespace Foundry.Domain.Design;

/// <summary>
/// The path parameter values each operation's examples already took in one design, so that each example of an
/// operation takes its own: Microcks dispatches <c>/pastry/{name}</c> on them and serves one example per value (PRD §5,
/// E1.2). Each path parameter is told apart by its <see cref="FieldAddress"/>, its operation and its path. Lives for
/// one design; the next design starts empty.
/// </summary>
internal sealed class DispatchKeys
{
    private const int NumberedCandidates = 1000;
    private static readonly ValueOrigin Origin = ValueOrigin.DispatchKey();

    private readonly Dictionary<FieldAddress, TakenValues> taken = [];

    /// <summary>
    /// The first candidate the field's operation has not taken yet, now taken: the resolved value, then the other
    /// values of the sources, then the next value the contract enumerates (origin <c>contract</c>), else a number
    /// counted from the field's minimum (else 1), or a text numbered after the resolved value
    /// (<c>Millefeuille-2</c>) or after the parameter itself (<c>name-1</c>), origin <c>dispatch key</c>, then, where
    /// the schema accepts no such number (a pattern, a UUID), a value drawn again (<c>CL-91</c> after <c>CL-40365</c>).
    /// Only a candidate the schema accepts is taken besides the resolved one; with none left, the parameter keeps its
    /// resolved value.
    /// </summary>
    internal ResolvedValue? Claim(ValueField field, ResolvedValue? resolved, IEnumerable<ResolvedValue> alternatives, IEnumerable<ResolvedValue> drawnAgain)
    {
        var used = Of(field);
        var accepted = alternatives.Concat(Numbered(field, resolved)).Where(Accepts).Concat(used.DrawnAgain(drawnAgain.Where(Accepts)));
        var candidates = resolved is null ? accepted : accepted.Prepend(resolved);
        return candidates.FirstOrDefault(candidate => used.Take(candidate.Value)) ?? resolved;

        bool Accepts(ResolvedValue candidate) => field.Schema.Accepts(candidate.Value);
    }

    /// <summary>The same values taken, apart from these from now on: a trial design takes its values there, and they are adopted only when its example is kept.</summary>
    internal DispatchKeys Copy()
    {
        var copied = new DispatchKeys();
        foreach (var (address, values) in taken)
        {
            copied.taken[address] = values.Copy();
        }
        return copied;
    }

    /// <summary>Takes every value a trial took, as the trial took them.</summary>
    internal void Adopt(DispatchKeys trial)
    {
        taken.Clear();
        foreach (var (address, values) in trial.taken)
        {
            taken[address] = values.Copy();
        }
    }

    /// <summary>The value a technique set on the path parameter, taken.</summary>
    internal void Take(ValueField field, ExampleValue value) => Of(field).Take(value);

    private TakenValues Of(ValueField field)
    {
        if (!taken.TryGetValue(field.Address, out var values))
        {
            values = new TakenValues();
            taken[field.Address] = values;
        }
        return values;
    }

    private static IEnumerable<ResolvedValue> Numbered(ValueField field, ResolvedValue? resolved)
    {
        var schema = field.Schema;
        if (schema.Enumeration.Enumerates())
        {
            return schema.Enumeration.First(NumberedCandidates).Select(value => new ResolvedValue(value, ValueOrigin.Contract()));
        }
        if (schema.IsNumeric())
        {
            var first = schema.Range.Minimum is { } least ? decimal.Ceiling(least.Value) : decimal.One;
            return Enumerable.Range(0, NumberedCandidates)
                .Select(offset => Dispatched(new ExampleValue((first + offset).ToString(CultureInfo.InvariantCulture))));
        }
        if (!schema.IsText())
        {
            return [];
        }
        var text = resolved is null ? field.Name : resolved.Value.Text();
        var start = resolved is null ? 1 : 2;
        return Enumerable.Range(start, NumberedCandidates)
            .Select(number => Dispatched(ExampleValue.OfText(text + "-" + number.ToString(System.Globalization.CultureInfo.InvariantCulture))));
    }

    private static ResolvedValue Dispatched(ExampleValue value) => new(value, Origin);
}
