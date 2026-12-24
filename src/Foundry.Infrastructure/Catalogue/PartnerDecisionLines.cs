using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// A decision about the partner companies as one JSON line (FR-601, FR-602, Q1), the same in the file and in the database of
/// the state: its identifier, the API, what was decided, who decided it and the instant. <c>opening</c> or <c>closing</c> an
/// API, or the <c>dismissal</c> of the opening an import proposed, carries the company, in the partnership it was decided in (<see cref="PartnerCompanyId.Text"/>); <c>masking</c> a part of it, or <c>lifting</c> the mask, carries the operation, by its verb and
/// path and its <c>operationId</c>, and the field with its place, or the example, neither for the whole operation. A line that
/// cannot be read is skipped and reported.
/// </summary>
internal static class PartnerDecisionLines
{
    private const string Opening = "opening";
    private const string Closing = "closing";
    private const string Dismissal = "dismissal";
    private const string Masking = "masking";
    private const string Lifting = "lifting";

    /// <summary>The line of this opening, closing or dismissal.</summary>
    internal static string LineOf(PartnerDecisionId id, PartnerDecision decision) => Written(new PartnerDecisionLine(
        id.Text, decision.Api.Value, decision.Company.Text, KindOf(decision.Move.Kind), decision.Trace.By.Name, StoreFiles.InstantText(decision.Trace.At)));

    /// <summary>The line of this masking or lifting.</summary>
    internal static string LineOf(PartnerDecisionId id, PartnerMaskDecision decision)
    {
        var part = decision.Mask.Part;
        var field = (part as MaskedField)?.Field;
        return Written(new PartnerDecisionLine(id.Text, decision.Api.Value, null, decision.Masks ? Masking : Lifting, decision.Trace.By.Name, StoreFiles.InstantText(decision.Trace.At))
        {
            Operation = part.Operation.Value,
            OperationId = decision.Mask.Id?.Text,
            Place = field?.Place,
            Field = field?.Path,
            Example = (part as MaskedExample)?.Example,
        });
    }

    /// <summary>The identifier of the decision of a line; none when the line cannot be read.</summary>
    internal static string? IdOf(string line, Action<string> skipped) => Read(line, skipped)?.Id;

    /// <summary>The openings, closings and dismissals of these lines, in their order, a line that cannot be read skipped and reported to <paramref name="skipped"/>.</summary>
    internal static PartnerDecisions DecisionsOf(IEnumerable<string> lines, Action<string> skipped) =>
        PartnerDecisions.Of([.. ReadAll(lines, skipped).Where(line => line.Kind is Opening or Closing or Dismissal).Select(DecisionOf)]);

    /// <summary>The maskings and liftings of these lines, in their order, a line that cannot be read skipped and reported to <paramref name="skipped"/>.</summary>
    internal static PartnerMaskDecisions MasksOf(IEnumerable<string> lines, Action<string> skipped) =>
        PartnerMaskDecisions.Of([.. ReadAll(lines, skipped).Where(line => line.Kind is Masking or Lifting).Select(MaskOf)]);

    private static string KindOf(PartnerDecisionKind kind) => kind switch
    {
        PartnerDecisionKind.Opening => Opening,
        PartnerDecisionKind.Dismissal => Dismissal,
        _ => Closing,
    };

    private static PartnerDecisionKind KindOf(string kind) => kind switch
    {
        Opening => PartnerDecisionKind.Opening,
        Dismissal => PartnerDecisionKind.Dismissal,
        _ => PartnerDecisionKind.Closing,
    };

    private static string Written(PartnerDecisionLine line) => JsonSerializer.Serialize(line, PartnerDecisionLineJson.Default.PartnerDecisionLine);

    private static IEnumerable<PartnerDecisionLine> ReadAll(IEnumerable<string> lines, Action<string> skipped) =>
        lines.Select(line => Read(line, skipped)).OfType<PartnerDecisionLine>();

    private static PartnerDecisionLine? Read(string line, Action<string> skipped)
    {
        try
        {
            return JsonSerializer.Deserialize(line, PartnerDecisionLineJson.Default.PartnerDecisionLine) is
            { Id: not null, Api.Length: > 0, By: not null, At: not null } read && !string.IsNullOrWhiteSpace(read.By) && IsWhole(read)
                ? Checked(read)
                : Skipped(skipped);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            return Skipped(skipped);
        }
    }

    /// <summary>Whether the line names all its kind of decision needs.</summary>
    private static bool IsWhole(PartnerDecisionLine line) => line.Kind switch
    {
        Opening or Closing or Dismissal => PartnerCompanyId.Read(line.Company) is not null,
        Masking or Lifting => line is { Operation.Length: > 0 } and ({ Field: null, Place: null } or { Field: not null, Place: not null, Example: null }),
        _ => false,
    };

    /// <summary>The line, once its instant reads as one: refused with <see cref="FormatException"/> otherwise.</summary>
    private static PartnerDecisionLine Checked(PartnerDecisionLine line)
    {
        _ = StoreFiles.Instant(line.At);
        return line;
    }

    private static PartnerDecisionLine? Skipped(Action<string> skipped)
    {
        // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
        skipped("a decision about a partner company that cannot be read");
        return null;
    }

    private static PartnerDecision DecisionOf(PartnerDecisionLine line) => new(
        new PartnerMove(new PartnerOpening(new ApiName(line.Api), PartnerCompanyId.Read(line.Company)!),
            KindOf(line.Kind)),
        TraceOf(line));

    private static PartnerMaskDecision MaskOf(PartnerDecisionLine line) => new(
        new PartnerMaskMove(
            new ApiMask(new ApiName(line.Api), new PartnerMask(PartOf(line), line.OperationId is { } id ? new OperationId(id) : null)),
            line.Kind == Masking ? PartnerMaskKind.Masking : PartnerMaskKind.Lifting),
        TraceOf(line));

    private static MaskedPart PartOf(PartnerDecisionLine line)
    {
        var operation = new OperationKey(line.Operation!);
        return line switch
        {
            { Field: { } path, Place: { } place } => new MaskedField(operation, new FieldSpot(place, path)),
            { Example: { } example } => new MaskedExample(operation, example),
            _ => new MaskedOperation(operation),
        };
    }

    private static PartnerDecisionTrace TraceOf(PartnerDecisionLine line) => new(new PartnerDecider(line.By), StoreFiles.Instant(line.At));
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record PartnerDecisionLine(string Id, string Api, string? Company, string Kind, string By, string At)
{
    public string? Operation { get; init; }

    public string? OperationId { get; init; }

    public string? Place { get; init; }

    public string? Field { get; init; }

    public string? Example { get; init; }
}

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names, what a kind of decision does not carry left out.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(PartnerDecisionLine))]
internal sealed partial class PartnerDecisionLineJson : JsonSerializerContext;
