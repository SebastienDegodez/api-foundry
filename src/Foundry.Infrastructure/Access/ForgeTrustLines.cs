using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// A decision on a trusted forge as one JSON line (EP-007), the same in the file and in the database of the state: its identifier, what was
/// done (<c>declared</c>, <c>withdrawn</c>), the forge, the identifier of the organisation and its name, who decided it and when.
/// </summary>
internal static class ForgeTrustLines
{
    private const string Declared = "declared";
    private const string Withdrawn = "withdrawn";

    /// <summary>The line of this decision.</summary>
    internal static string LineOf(RoleDecisionId id, ForgeTrustDecision decision)
    {
        var ((step, (organisation, name)), (person, at)) = decision;
        return JsonSerializer.Serialize(
            new ForgeTrustLine(id.Text, step == ForgeTrustStep.Declaration ? Declared : Withdrawn, Forge.AzureDevOps.Identifier, organisation.Text, name.Value, person, StoreFiles.InstantText(at)),
            ForgeTrustLineJson.Default.ForgeTrustLine);
    }

    /// <summary>
    /// The decision of this line. One that cannot be read, or of a step or a forge this version does not know, is never skipped: skipping a
    /// withdrawal would trust its organisation again.
    /// </summary>
    /// <exception cref="InvalidDataException">The line cannot be read.</exception>
    internal static ForgeTrustDecision DecisionOf(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, ForgeTrustLineJson.Default.ForgeTrustLine) is { } read ? DecisionOf(read) : throw Unreadable(null);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            throw Unreadable(error);
        }
    }

    private static ForgeTrustDecision DecisionOf(ForgeTrustLine line) =>
        line.Forge == Forge.AzureDevOps.Identifier && ForgeOrganisationId.Read(line.Organisation) is { } id && ForgeOrganisationName.Named(line.Name) is { } name
            && line is { Person: { } by, At: { } at }
            ? new ForgeTrustDecision(new ForgeTrustChange(StepOf(line.Step), new ForgeOrganisation(id, name)), new RoleTrace(by, StoreFiles.Instant(at)))
            : throw Unreadable(null);

    private static ForgeTrustStep StepOf(string? step) => step switch
    {
        Declared => ForgeTrustStep.Declaration,
        Withdrawn => ForgeTrustStep.Withdrawal,
        _ => throw Unreadable(null),
    };

    private static InvalidDataException Unreadable(Exception? cause) => new("a decision on a trusted forge cannot be read", cause);
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record ForgeTrustLine(string? Id, string? Step, string? Forge, string? Organisation, string? Name, string? Person, string? At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ForgeTrustLine))]
internal sealed partial class ForgeTrustLineJson : JsonSerializerContext;
