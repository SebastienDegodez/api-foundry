using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// <c>generators.required</c> v1: what a required property becomes when no rank of PRD §9 gives it a value, from its
/// contract alone, never a business value (E1.8). A boolean takes one of its two values, drawn from the team's seed; the
/// <c>code</c> of an error response takes its status's code (<see cref="ErrorCodes"/>, <c>NOT_FOUND</c>); both are noted
/// <c>DeducedValueToReview</c>, so that whoever runs after Foundry, a person or an AI agent, never takes them for final.
/// An identifier (<c>id</c>, <c>claimId</c>, <c>claim_id</c>) is numbered after its name as a path parameter is
/// (<c>claimId-1</c>, <see cref="DispatchKeys"/>), and noted <c>GenericPlaceholder</c>. Each value is kept only when the
/// property's schema accepts it. Anything else is left out of the example and noted <c>RequiredValueToComplete</c>: nothing
/// is invented.
/// </summary>
internal sealed partial class RequiredValues
{
    internal static readonly AlgorithmReference Algorithm = new("generators.required", 1);
    private static readonly ValueOrigin Origin = ValueOrigin.GeneratedBy(Algorithm);
    private static readonly IReadOnlyList<string> Booleans = ["true", "false"];
    private const string Code = "code";

    private readonly FieldDraws draws;

    internal RequiredValues(Seed seed, IDrawSource source)
    {
        draws = new FieldDraws(seed, source);
    }

    /// <summary>
    /// The value of a required property no rank resolved, recorded with its origin and noted, in a response of
    /// <paramref name="status"/> (none for a request); none, the property noted to complete, when the contract gives none.
    /// </summary>
    internal ExampleValue? Completed(ValueField field, string? status, ValueRecorder recorder)
    {
        if (Accepted(field, Deduced(field, status)) is { } deduced)
        {
            recorder.Note(field.Path, ValueNote.DeducedValueToReview);
            return recorder.Record(field.Path, new ResolvedValue(deduced, Origin));
        }

        var placeholder = Accepted(field, Placeholder(field));
        recorder.Note(field.Path, placeholder is null ? ValueNote.RequiredValueToComplete : ValueNote.GenericPlaceholder);
        return placeholder is null ? null : recorder.Record(field.Path, new ResolvedValue(placeholder, Origin));
    }

    private ExampleValue? Deduced(ValueField field, string? status)
    {
        if (field.Schema.IsBoolean())
        {
            return new ExampleValue(draws.Of(Algorithm, field).OneOf(Booleans));
        }

        var code = status is null || field.NormalizedName() != Code ? null : ErrorCodes.Of(status);
        return code is null ? null : ExampleValue.OfText(code);
    }

    private static ExampleValue? Placeholder(ValueField field) =>
        field.Schema.IsText() && Identifier().IsMatch(field.Name) ? ExampleValue.OfText(field.Name + "-1") : null;

    private static ExampleValue? Accepted(ValueField field, ExampleValue? value) =>
        value is not null && field.Schema.Accepts(value) ? value : null;

    /// <summary><c>id</c>, or a name ending with <c>Id</c>, <c>ID</c>, <c>_id</c> or <c>-id</c>.</summary>
    [GeneratedRegex(@"(?:\A[Ii][Dd]|[a-z0-9]I[Dd]|[_-][Ii][Dd])\z", RegexOptions.CultureInvariant)]
    private static partial Regex Identifier();
}
