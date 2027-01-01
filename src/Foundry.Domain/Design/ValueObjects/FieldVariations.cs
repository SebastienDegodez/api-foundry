namespace Foundry.Domain.Design;

/// <summary>
/// How each field its contract declares varied across the calls of one class, the fields the class carries, in contract
/// order (E2.14, E2.15). The fields of a later call follow those of the first one by one: the contract gives them; one it does not carry, a call
/// of GraphQL that did not ask for it, changes nothing.
/// </summary>
internal sealed class FieldVariations
{
    private readonly IReadOnlyList<FieldVariation?> declared;
    private readonly IReadOnlyList<FieldVariation> variations;

    private FieldVariations(IEnumerable<FieldVariation?> declared)
    {
        this.declared = [.. declared];
        variations = [.. this.declared.OfType<FieldVariation>()];
    }

    /// <summary>The fields of the first call of a class.</summary>
    internal static FieldVariations Of(FieldReadings first) => new(first.All.Select(Started));

    /// <summary>The same fields once a later call of the class gave them these values.</summary>
    internal FieldVariations Next(FieldReadings call) => new(declared.Zip(call.All, (variation, reading) => variation?.Next(reading)));

    /// <summary>The fields of that call, with what the calls before it told of them.</summary>
    internal FieldVariations From(FieldReadings call) => new(declared.Zip(call.All, (variation, reading) => reading.Value is null ? null : variation?.From(reading) ?? Started(reading)));

    private static FieldVariation? Started(FieldReading reading) => reading.Value is null ? null : FieldVariation.Of(reading);

    /// <summary>
    /// The candidate with each response field that changed at every call within one form written as its Microcks
    /// expression, unless its value is one the candidate's request sent, in a parameter or a body field at any depth
    /// (E2.14); each body field whose observed text holds <c>{{</c> noted <c>ObservedTemplate</c>, kept as observed, so
    /// that a reviewer tells it from an expression Foundry wrote.
    /// </summary>
    internal Example Stabilized(Example candidate)
    {
        // Stryker disable once String : exception message, read by no behaviour
        var stable = variations.Where(ChangesOnItsOwn).Aggregate(candidate,
            (example, variation) => variation.Field.Rewritten(example, variation.Expression()
                ?? throw new InvalidOperationException("No value present")));
        var noted = variations.Where(variation => variation.HoldsTemplate())
            .Aggregate(stable, (example, variation) => variation.TemplateNoted(example));
        return UndeclaredTemplates(noted);
    }

    /// <summary>
    /// The candidate with each member of its response body that holds <c>{{</c> and no declared field reads noted
    /// <c>ObservedTemplate</c> too: Microcks would read it as a template all the same.
    /// </summary>
    private Example UndeclaredTemplates(Example candidate)
    {
        IReadOnlyList<ValuePath> read = [.. variations.Select(variation => variation.Path())];
        var body = candidate.Response().Payload?.Body;
        IEnumerable<ValuePath> members = body is null ? [] : TemplateMembers.Of(body, ValuePath.ResponseBody());
        return members.Where(path => !read.Contains(path))
            .Aggregate(candidate, (example, path) => example.Noted(new ValueNote(path, ValueNote.ObservedTemplate)));
    }

    /// <summary>
    /// The candidate with each field the calls gave and nothing else traced traced to the observed call it was copied
    /// from (E2.3, E2.15), so that its confidence score weighs every value it holds (E4.6).
    /// </summary>
    internal Example Observed(Example candidate) =>
        variations.Aggregate(candidate, (example, variation) => variation.Observed(example));

    /// <summary>Whether one of its body fields arrived masked (E2.15).</summary>
    internal bool HoldsMaskedValue() => variations.Any(variation => variation.IsMasked());

    /// <summary>
    /// The candidate with each masked body field set to the value the resolution of PRD §9 gives it, or noted
    /// <c>MaskedValueToComplete</c> when none does, or when there is no resolution, the team space having no seed (E2.15).
    /// Masked fields of the same name take the same value, drawn once: a response that sends back the masked
    /// <c>email</c> its request carried still sends back the request's.
    /// </summary>
    internal Example Unmasked(Example candidate, ValueResolution? resolution)
    {
        Dictionary<FieldPath, ResolvedValue?> drawn = [];
        return variations.Where(variation => variation.IsMasked()).Aggregate(candidate,
            (example, variation) => variation.Unmasked(example, Drawn(drawn, variation, example, resolution)));
    }

    /// <summary>The value drawn for the place of that field, drawn the first time a field of that place asks.</summary>
    private static ResolvedValue? Drawn(
        Dictionary<FieldPath, ResolvedValue?> drawn, FieldVariation variation, Example example, ValueResolution? resolution)
    {
        var place = variation.Place();
        if (drawn.TryGetValue(place, out var value))
        {
            return value;
        }
        return drawn[place] = variation.Resolved(example, resolution);
    }

    private bool ChangesOnItsOwn(FieldVariation variation) =>
        variation.Expression() is not null
        && !variations.Any(other => other.IsInRequest() && other.First().Equals(variation.First()));
}
