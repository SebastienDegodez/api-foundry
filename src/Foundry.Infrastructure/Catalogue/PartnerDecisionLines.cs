using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// A decision opening or closing an API to a partner company as one JSON line (FR-601, Q1), the same in the file and in the
/// database of the state: its identifier, the API, the company, <c>opening</c> or <c>closing</c>, who decided it and the
/// instant. A line that cannot be read is skipped and reported.
/// </summary>
internal static class PartnerDecisionLines
{
    private const string Opening = "opening";
    private const string Closing = "closing";

    /// <summary>The line of this decision.</summary>
    internal static string LineOf(PartnerDecisionId id, PartnerDecision decision) => JsonSerializer.Serialize(new PartnerDecisionLine(
        id.Text, decision.Api.Value, decision.Company.Value, decision.Opens ? Opening : Closing, decision.Trace.By.Name,
        StoreFiles.InstantText(decision.Trace.At)), PartnerDecisionLineJson.Default.PartnerDecisionLine);

    /// <summary>The identifier of the decision of a line; none when the line cannot be read.</summary>
    internal static string? IdOf(string line, Action<string> skipped) => Read(line, skipped)?.Id;

    /// <summary>The decisions of these lines, in their order, a line that cannot be read skipped and reported to <paramref name="skipped"/>.</summary>
    internal static PartnerDecisions DecisionsOf(IEnumerable<string> lines, Action<string> skipped) =>
        PartnerDecisions.Of([.. lines.Select(line => Read(line, skipped)).OfType<PartnerDecisionLine>().Select(DecisionOf)]);

    private static PartnerDecisionLine? Read(string line, Action<string> skipped)
    {
        try
        {
            return JsonSerializer.Deserialize(line, PartnerDecisionLineJson.Default.PartnerDecisionLine) is
            { Id: not null, Api.Length: > 0, Company: not null, Kind: Opening or Closing, By: not null, At: not null } read
                && PartnerCompanyId.IsPartnerCompany(read.Company) && !string.IsNullOrWhiteSpace(read.By)
                ? Checked(read)
                : Skipped(skipped);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            return Skipped(skipped);
        }
    }

    /// <summary>The line, once its instant reads as one: refused with <see cref="FormatException"/> otherwise.</summary>
    private static PartnerDecisionLine Checked(PartnerDecisionLine line)
    {
        _ = StoreFiles.Instant(line.At);
        return line;
    }

    private static PartnerDecisionLine? Skipped(Action<string> skipped)
    {
        // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
        skipped("a decision opening an API to a partner company that cannot be read");
        return null;
    }

    private static PartnerDecision DecisionOf(PartnerDecisionLine line) => new(
        new PartnerMove(new PartnerOpening(new ApiName(line.Api), new PartnerCompanyId(line.Company)),
            line.Kind == Opening ? PartnerDecisionKind.Opening : PartnerDecisionKind.Closing),
        new PartnerDecisionTrace(new PartnerDecider(line.By), StoreFiles.Instant(line.At)));
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record PartnerDecisionLine(string Id, string Api, string Company, string Kind, string By, string At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(PartnerDecisionLine))]
internal sealed partial class PartnerDecisionLineJson : JsonSerializerContext;
