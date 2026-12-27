using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The path parameter values each operation's examples already took in one design, so that each example of an
/// operation takes its own: Microcks dispatches <c>/pastry/{name}</c> on them and serves one example per value (PRD §5,
/// E1.2). Each path parameter is told apart by its <see cref="FieldAddress"/>, its operation and its path. Lives for
/// one design; the next design starts empty. Keeps the requests those examples send too, so that an example its body or
/// another parameter tells apart is not given an identifier of its own that its schema only gives by drawing again.
/// </summary>
internal sealed class DispatchKeys
{
    private const int NumberedCandidates = 1000;
    private static readonly ValueOrigin Origin = ValueOrigin.DispatchKey();

    private readonly Dictionary<FieldAddress, TakenValues> taken = [];
    private readonly HashSet<string> sent = [];

    /// <summary>
    /// The first candidate the field's operation has not taken yet, now taken: the resolved value, then the other
    /// values of the sources, then the next value the contract enumerates (origin <c>contract</c>), else a number
    /// counted from the field's minimum (else 1), or a text numbered after the resolved value
    /// (<c>Millefeuille-2</c>) or after the parameter itself (<c>name-1</c>), origin <c>dispatch key</c>.
    /// Only a candidate the schema accepts is taken besides the resolved one. A value the team gives is never replaced: a
    /// scenario's stays as it is, a dictionary's gives way to the other values of the dictionaries only. With none left, the
    /// parameter shares its resolved value, unless it is told apart (<see cref="DrawnAgain"/>).
    /// </summary>
    internal ResolvedValue? Claim(ValueField field, ResolvedValue? resolved, IEnumerable<ResolvedValue> alternatives)
    {
        var used = Of(field);
        var accepted = Others(field, resolved, alternatives).Where(candidate => field.Schema.Accepts(candidate.Value));
        var candidates = resolved is null ? accepted : accepted.Prepend(resolved);
        return candidates.FirstOrDefault(candidate => used.Take(candidate.Value));
    }

    /// <summary>
    /// The value the field takes when none of its candidates is left (<see cref="Claim"/>) and its schema accepts no number (a
    /// pattern, a UUID): one drawn again (<c>CL-91</c> after <c>CL-40365</c>), that no example took when the path alone tells the
    /// example apart (<paramref name="alone"/>), else the resolved value the others share, or, when a named example of
    /// the contract takes that one, the first drawn that none of them takes. A value the team gives is kept.
    /// </summary>
    internal ResolvedValue? DrawnAgain(ValueField field, ResolvedValue? resolved, IEnumerable<ResolvedValue> draws, bool alone)
    {
        var used = Of(field);
        if (resolved is null || resolved.Origin.IsGivenByTheTeam() || !(alone || used.Serves(resolved.Value)))
        {
            return resolved;
        }

        var drawn = used.DrawnAgain(draws.Where(candidate => field.Schema.Accepts(candidate.Value)));
        var found = drawn.FirstOrDefault(candidate => alone ? used.Take(candidate.Value) : !used.Serves(candidate.Value));
        if (found is not null)
        {
            used.Take(found.Value);
        }

        return found ?? resolved;
    }

    /// <summary>Keeps the request an example of the operation sends; whether no example of it sent the same one before.</summary>
    internal bool Send(OperationKey operation, ExampleRequest request) => sent.Add(request.Sent(operation));

    /// <summary>Takes the value a named example of the contract gives the path parameter.</summary>
    internal void Serve(ValueField field, ExampleValue value) => Of(field).Serve(value);

    /// <summary>Whether a named example of the contract takes the value.</summary>
    internal bool Serves(FieldAddress address, ExampleValue value) => taken.TryGetValue(address, out var values) && values.Serves(value);

    /// <summary>The same values taken, apart from these from now on: a trial design takes its values there, and they are adopted only when its example is kept.</summary>
    internal DispatchKeys Copy()
    {
        var copied = new DispatchKeys();
        foreach (var (address, values) in taken)
        {
            copied.taken[address] = values.Copy();
        }

        copied.sent.UnionWith(sent);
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

        sent.UnionWith(trial.sent);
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

    private static IEnumerable<ResolvedValue> Others(ValueField field, ResolvedValue? resolved, IEnumerable<ResolvedValue> alternatives) =>
        resolved?.Origin switch
        {
            { Rank: ValueRank.Gherkin } => [],
            { } origin when origin.IsGivenByTheTeam() => alternatives,
            _ => alternatives.Concat(Numbered(field, resolved)),
        };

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
            .Select(number => Dispatched(ExampleValue.OfText(text + "-" + number.ToString(CultureInfo.InvariantCulture))));
    }

    private static ResolvedValue Dispatched(ExampleValue value) => new(value, Origin);
}
