using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// A decision about a partner company as one JSON line (FR-603), the same in the file and in the database of the state: its
/// identifier, the slug and the name of the company, its issuer, its administrator, who decided and the instant. A line without
/// <c>kind</c> declares the company, as every line did before one could be changed; a <c>change</c> carries all the company became, the
/// address of its portal with it; a <c>withdrawal</c> takes the company of that slug off. The companies are what these lines make
/// of them, one after the other. A declaration from a file also carries the address of the portal when it is not the slug, and the
/// openings <c>proposed</c>, each API with its owner teams then: an empty list tells an import from a declaration typed. A line that cannot be applied, damaged or of a later version, may be a withdrawal: it closes the
/// company it names, until a declaration after it (<see cref="PartnerCompanies.Closed"/>), and is reported; one that names no
/// company fails the reading, since any of them may be concerned.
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
        var written = (change.To is { } company ? Holding(line, change, company) : line) with { Proposed = ProposedIn(decision) };
        return JsonSerializer.Serialize(written, PartnerCompanyLineJson.Default.PartnerCompanyLine);
    }

    /// <summary>Whether this text is a whole line, rather than one a crash tore: JSON to its end.</summary>
    internal static bool IsWhole(string text)
    {
        try
        {
            using var _ = JsonDocument.Parse(text);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// The companies these lines leave, and every decision that made them so; <see cref="PartnerCompaniesUnavailableException"/>
    /// when a line does not tell which company it is about.
    /// </summary>
    internal static PartnerCompanies CompaniesOf(IEnumerable<string> lines, Action<string> skipped)
    {
        var known = PartnerCompanies.None;
        foreach (var (position, line) in lines.Index())
        {
            known = Read(line, known) is { } decision ? known.Once(decision) : Closed(known, line, position, skipped);
        }

        return known;
    }

    /// <summary>
    /// Whether this decision is new after those of these lines: false when its identifier is already kept; refused as
    /// <see cref="PartnerCompanies.Admit"/> refuses it on what they leave.
    /// </summary>
    internal static bool Admits(IEnumerable<string> lines, PartnerCompanyDecision decision, Action<string> skipped)
    {
        var known = CompaniesOf(lines, skipped);
        if (known.Journal.Keeps(decision.By.Id))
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

    private static IReadOnlyList<ProposedOpeningLine>? ProposedIn(PartnerCompanyDecision decision) => decision is PartnerCompanyImport import
        ? [.. import.Proposed.Select(opening => new ProposedOpeningLine(opening.Api.Value, [.. opening.Owner.Teams.Select(team => team.Value)]))]
        : null;

    /// <summary>The line with what the company is; a declaration says no address when its slug is the address.</summary>
    private static PartnerCompanyLine Holding(PartnerCompanyLine line, PartnerCompanyChange change, FederatedCompany company) => line with
    {
        Name = company.Portal.Name,
        Address = change.Declares && company.Portal.Addresses.Count() == 1 ? null : company.Portal.Addresses.Current.Value,
        Issuer = company.Issuer.Value,
        Administrator = company.Federation.Administrator!.Email,
    };

    /// <summary>
    /// The decision of this line, made on these companies; none when it cannot be read, comes not after the lines before it, or
    /// would not be admitted on what they leave (<see cref="PartnerCompanies.Admit"/>).
    /// </summary>
    private static PartnerCompanyDecision? Read(string line, PartnerCompanies known)
    {
        try
        {
            if (JsonSerializer.Deserialize(line, PartnerCompanyLineJson.Default.PartnerCompanyLine) is not { Id: { } id, By: { } by, At: { } at } read
                || !Guid.TryParseExact(id, "N", out var identifier) || known.Journal.Keeps(new PartnerDeclarationId(identifier)) || ChangeOf(read, known) is not { } change)
            {
                return null;
            }

            known.Admit(change);
            var signed = new PartnerSignature(new PartnerDeclarationId(identifier), new PartnerDecisionTrace(new PartnerDecider(by), StoreFiles.Instant(at)));
            return read is { Kind: null, Proposed: { } proposed } ? new PartnerCompanyImport(change, signed, ProposedOpenings.Of(proposed.Select(OpeningOf))) : new OrdinaryPartnerCompanyDecision(change, signed);
        }
        catch (Exception error) when (error is JsonException or FormatException or ArgumentException
            or PartnerIssuerUnreadableException or PartnerAdministratorUnreadableException or PartnerPortalAddressUnreadableException or PartnerCompanyNameUnreadableException
            or PartnerCompanyAlreadyDeclaredException or PartnerPortalAddressTakenException or PartnerIssuerTakenException)
        {
            return null;
        }
    }

    private static PartnerCompanyChange? ChangeOf(PartnerCompanyLine line, PartnerCompanies known)
    {
        var company = new PartnerCompanyId(line.Company!);
        return (line.Kind, known.WithSlugOf(company.Value)?.Declared) switch
        {
            (null, _) => PartnerCompanyChange.Declaring(new FederatedCompany(
                PartnerCompany.At(known.Journal.Beginning(company), line.Name, PortalAddress.Of(line.Address ?? company.Value)), FederationOf(line))),
            (Change, { } from) => PartnerCompanyChange.Changing(from, from.Become(from.Portal.Renamed(line.Name).MovedTo(PortalAddress.Of(line.Address)), FederationOf(line))),
            (Withdrawal, { } from) => PartnerCompanyChange.Withdrawing(from),
            _ => null,
        };
    }

    /// <summary>The opening proposed; refused with <see cref="FormatException"/> when it names no API or no team, which nobody could answer.</summary>
    private static ProposedOpening OpeningOf(ProposedOpeningLine? line) => line is { Api.Length: > 0, Teams.Count: > 0 }
        ? new ProposedOpening(new ApiName(line.Api), ApiOwner.Of(line.Teams.Select(team => new TeamSpaceId(team))))
        : throw new FormatException();

    private static PartnerFederation FederationOf(PartnerCompanyLine line) => new(PartnerIssuer.Of(line.Issuer), PartnerAdministrator.Of(line.Administrator));

    /// <summary>These companies without the one this line names, which cannot be told a partner any more.</summary>
    private static PartnerCompanies Closed(PartnerCompanies known, string line, int position, Action<string> skipped)
    {
        if (CompanyNamedBy(line) is not { } company)
        {
            skipped($"line {position + 1} of the journal of the partner companies names no company: none can be told a partner until it is repaired or removed");
            throw new PartnerCompaniesUnavailableException(new InvalidDataException("A decision about a partner company names none"));
        }

        skipped($"line {position + 1} of the journal of the partner companies cannot be applied: {company.Value} is closed until it is declared again");
        return known.Closed(company, EndBy(line, position));
    }

    /// <summary>The company a line names, whatever the rest of it is worth.</summary>
    private static PartnerCompanyId? CompanyNamedBy(string line)
    {
        try
        {
            using var read = JsonDocument.Parse(line);
            return read.RootElement.ValueKind == JsonValueKind.Object && read.RootElement.TryGetProperty("company", out var company)
                && company.ValueKind == JsonValueKind.String && company.GetString() is { } slug && PartnerCompanyId.IsPartnerCompany(slug)
                    ? new PartnerCompanyId(slug) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>What identifies the end this line is, the same at each reading and on each replica: two lines, even the same, are two ends.</summary>
    private static Guid EndBy(string line, int position) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes(position.ToString(CultureInfo.InvariantCulture) + "\n" + line)).AsSpan(0, 16));
}

/// <summary>One decision as a line. Additions only: a line without <c>kind</c> declares the company.</summary>
internal sealed record PartnerCompanyLine(string? Id, string? Kind, string? Company, string? By, string? At)
{
    public string? Name { get; init; }

    public string? Address { get; init; }

    public string? Issuer { get; init; }

    public string? Administrator { get; init; }

    public IReadOnlyList<ProposedOpeningLine>? Proposed { get; init; }
}

/// <summary>An opening an import proposed: the API, and the teams that owned it then.</summary>
internal sealed record ProposedOpeningLine(string Api, IReadOnlyList<string> Teams);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names, what a kind of decision does not carry left out.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(PartnerCompanyLine))]
internal sealed partial class PartnerCompanyLineJson : JsonSerializerContext;
