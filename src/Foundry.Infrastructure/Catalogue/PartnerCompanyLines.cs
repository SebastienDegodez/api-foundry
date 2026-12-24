using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// A decision about a partner company as one JSON line (FR-603), the same in the file and in the database of the state: its
/// identifier, the slug and the name of the company, its issuer, its administrator, who decided and the instant. A line without
/// <c>kind</c> declares the company, as every line did before one could be changed; a <c>change</c> carries all the company became, the
/// address of its portal with it; a <c>withdrawal</c> takes the company of that slug off. The companies are what these lines make
/// of them, one after the other: a line that cannot be read, or that is about no company there is, is skipped and reported.
/// </summary>
internal static class PartnerCompanyLines
{
    private const string Change = "change";
    private const string Withdrawal = "withdrawal";

    /// <summary>The line of this decision.</summary>
    internal static string LineOf(PartnerCompanyDecision decision)
    {
        var (change, (id, trace)) = decision;
        var line = new PartnerCompanyLine(id.Text, KindOf(change), change.Id.Value, trace.By.Name, StoreFiles.InstantText(trace.At));
        return JsonSerializer.Serialize(change.To is { } company ? Holding(line, change, company) : line, PartnerCompanyLineJson.Default.PartnerCompanyLine);
    }

    /// <summary>The companies these lines leave, and every decision that made them so.</summary>
    internal static PartnerCompanies CompaniesOf(IEnumerable<string> lines, Action<string> skipped) =>
        lines.Aggregate(PartnerCompanies.None, (known, line) => Read(line, known) is { } decision ? known.Once(decision) : Skipped(known, skipped));

    /// <summary>
    /// Whether this decision is new after those of these lines: false when its identifier is already kept; refused as
    /// <see cref="PartnerCompanies.Admit"/> refuses it on what they leave.
    /// </summary>
    internal static bool Admits(IEnumerable<string> lines, PartnerCompanyDecision decision, Action<string> skipped)
    {
        var known = CompaniesOf(lines, skipped);
        if (known.Journal.Any(kept => kept.By.Id == decision.By.Id))
        {
            return false;
        }

        known.Admit(decision.Change);
        return true;
    }

    private static string? KindOf(PartnerCompanyChange change)
    {
        if (change.Declares)
        {
            return null;
        }

        return change.Withdraws ? Withdrawal : Change;
    }

    /// <summary>The line with what the company is; a declaration says no address, its slug being the address.</summary>
    private static PartnerCompanyLine Holding(PartnerCompanyLine line, PartnerCompanyChange change, FederatedCompany company) => line with
    {
        Name = company.Portal.Name,
        Address = change.Declares ? null : company.Portal.Addresses.Current.Value,
        Issuer = company.Issuer.Value,
        Administrator = company.Federation.Administrator!.Email,
    };

    /// <summary>The decision of this line, made on these companies; none when it cannot be read, or not after the lines before it.</summary>
    private static PartnerCompanyDecision? Read(string line, PartnerCompanies known)
    {
        try
        {
            return JsonSerializer.Deserialize(line, PartnerCompanyLineJson.Default.PartnerCompanyLine) is { Id: { } id, By: { } by, At: { } at } read
                && Guid.TryParseExact(id, "N", out var identifier) && ChangeOf(read, known) is { } change
                ? new PartnerCompanyDecision(change, new PartnerSignature(new PartnerDeclarationId(identifier), new PartnerDecisionTrace(new PartnerDecider(by), StoreFiles.Instant(at))))
                : null;
        }
        catch (Exception error) when (error is JsonException or FormatException or ArgumentException
            or PartnerIssuerUnreadableException or PartnerAdministratorUnreadableException or PartnerPortalAddressUnreadableException or PartnerCompanyNameUnreadableException)
        {
            return null;
        }
    }

    private static PartnerCompanyChange? ChangeOf(PartnerCompanyLine line, PartnerCompanies known)
    {
        var company = new PartnerCompanyId(line.Company!);
        return (line.Kind, known.WithSlugOf(company)?.Declared) switch
        {
            (null, null) => PartnerCompanyChange.Declaring(new FederatedCompany(new PartnerCompany(known.Journal.Beginning(company), line.Name!), FederationOf(line))),
            (Change, { } from) => PartnerCompanyChange.Changing(from, from.Become(from.Portal.Renamed(line.Name).MovedTo(PortalAddress.Of(line.Address)), FederationOf(line))),
            (Withdrawal, { } from) => PartnerCompanyChange.Withdrawing(from),
            _ => null,
        };
    }

    private static PartnerFederation FederationOf(PartnerCompanyLine line) => new(PartnerIssuer.Of(line.Issuer), PartnerAdministrator.Of(line.Administrator));

    private static PartnerCompanies Skipped(PartnerCompanies known, Action<string> skipped)
    {
        // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
        skipped("a decision about a partner company that cannot be read");
        return known;
    }
}

/// <summary>One decision as a line. Additions only: a line without <c>kind</c> nor <c>address</c> declares the company.</summary>
internal sealed record PartnerCompanyLine(string? Id, string? Kind, string? Company, string? By, string? At)
{
    public string? Name { get; init; }

    public string? Address { get; init; }

    public string? Issuer { get; init; }

    public string? Administrator { get; init; }
}

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names, what a kind of decision does not carry left out.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(PartnerCompanyLine))]
internal sealed partial class PartnerCompanyLineJson : JsonSerializerContext;
