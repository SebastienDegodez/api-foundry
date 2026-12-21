using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The declaration of a partner company as one JSON line (FR-603), the same in the file and in the database of the state: its
/// identifier, the slug and the name of the company, its issuer, its administrator, who declared it and the instant. A line
/// that cannot be read is skipped and reported.
/// </summary>
internal static class PartnerCompanyLines
{
    /// <summary>The line of this declaration, which an administrator traced.</summary>
    internal static string LineOf(PartnerDeclarationId id, PartnerDeclaration declaration)
    {
        var (company, federation) = declaration.Declared;
        var trace = declaration.Trace!;
        return JsonSerializer.Serialize(new PartnerCompanyLine(id.Text, company.Id.Value, company.Name, federation.Issuer.Value, federation.Administrator!.Email,
            trace.By.Name, StoreFiles.InstantText(trace.At)), PartnerCompanyLineJson.Default.PartnerCompanyLine);
    }

    /// <summary>The identifiers and the declarations of these lines, in their order, a line that cannot be read skipped and reported to <paramref name="skipped"/>.</summary>
    internal static IReadOnlyList<KeptPartnerCompany> KeptOf(IEnumerable<string> lines, Action<string> skipped) =>
        [.. lines.Select(line => Read(line, skipped)).OfType<KeptPartnerCompany>()];

    /// <summary>The companies of these lines.</summary>
    internal static PartnerCompanies CompaniesOf(IEnumerable<string> lines, Action<string> skipped) =>
        PartnerCompanies.Of(KeptOf(lines, skipped).Select(kept => kept.Declaration));

    /// <summary>
    /// Whether this declaration is new among those of these lines: false when its identifier is already kept; refused as
    /// <see cref="PartnerCompanies.Admit"/> refuses it when they hold its company or its issuer.
    /// </summary>
    internal static bool Admits(IEnumerable<string> lines, PartnerDeclarationId id, PartnerDeclaration declaration, Action<string> skipped)
    {
        var kept = KeptOf(lines, skipped);
        if (kept.Any(one => one.Id == id.Text))
        {
            return false;
        }

        PartnerCompanies.Of(kept.Select(one => one.Declaration)).Admit(declaration.Declared);
        return true;
    }

    private static KeptPartnerCompany? Read(string line, Action<string> skipped)
    {
        try
        {
            return JsonSerializer.Deserialize(line, PartnerCompanyLineJson.Default.PartnerCompanyLine) is { Id: not null, At: not null } read
                ? new KeptPartnerCompany(read.Id, DeclarationOf(read))
                : Skipped(skipped);
        }
        catch (Exception error) when (error is JsonException or FormatException or ArgumentException
            or PartnerIssuerUnreadableException or PartnerAdministratorUnreadableException)
        {
            return Skipped(skipped);
        }
    }

    private static PartnerDeclaration DeclarationOf(PartnerCompanyLine line) => new(
        new FederatedCompany(new PartnerCompany(new PartnerCompanyId(line.Company!), line.Name!),
            new PartnerFederation(PartnerIssuer.Of(line.Issuer), PartnerAdministrator.Of(line.Administrator))),
        new PartnerDecisionTrace(new PartnerDecider(line.By!), StoreFiles.Instant(line.At!)));

    private static KeptPartnerCompany? Skipped(Action<string> skipped)
    {
        // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
        skipped("the declaration of a partner company that cannot be read");
        return null;
    }
}

/// <summary>A declaration kept, and its identifier.</summary>
internal sealed record KeptPartnerCompany(string Id, PartnerDeclaration Declaration);

/// <summary>One declaration as a line. Additions only.</summary>
internal sealed record PartnerCompanyLine(string? Id, string? Company, string? Name, string? Issuer, string? Administrator, string? By, string? At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(PartnerCompanyLine))]
internal sealed partial class PartnerCompanyLineJson : JsonSerializerContext;
