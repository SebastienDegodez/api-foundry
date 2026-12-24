using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The file of an exported partner company (FR-601, FR-603), the document of <c>schemas/partner-company.v1.json</c>. Read as
/// anyone could have typed it: bounded, whole, in UTF-8, each key once, none unknown and none missing. Nothing of a refused file is told, nor logged.
/// </summary>
internal sealed class PartnerCompanyFiles : IPartnerCompanyFilesGateway
{
    private const int Version = 1;
    private const int Deepest = 16;

    private static readonly UTF8Encoding Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static readonly JsonDocumentOptions Bounded = new() { MaxDepth = Deepest, AllowDuplicateProperties = false };

    public string Write(PartnerCompanyExport exported)
    {
        var ((company, (issuer, administrator)), (named, unnamed)) = exported;
        return JsonSerializer.Serialize(
            new PartnerCompanyDocument(
                Version,
                new ExportedCompany(company.Id.Value, company.Name, company.Portal.Addresses.Current.Value, issuer.Value, administrator!.Email),
                [.. named.Select(api => api.Value)],
                unnamed),
            PartnerCompanyDocumentJson.Default.PartnerCompanyDocument);
    }

    public PartnerCompanyExport Read(ReadOnlyMemory<byte> file)
    {
        if (file.Length > IPartnerCompanyFilesGateway.LargestKibibytes * 1024)
        {
            throw new PartnerFileTooLargeException(IPartnerCompanyFilesGateway.LargestKibibytes);
        }

        return ExportOf(DocumentOf(file));
    }

    /// <summary>The document of this file; its version is told first, a later one having other keys.</summary>
    private static PartnerCompanyDocument DocumentOf(ReadOnlyMemory<byte> file)
    {
        try
        {
            using var read = JsonDocument.Parse(Strict.GetString(file.Span).TrimStart('\uFEFF'), Bounded);
            var version = read.RootElement.GetProperty("schemaVersion").GetInt64();
            return version == Version ? read.RootElement.Deserialize(PartnerCompanyDocumentJson.Default.PartnerCompanyDocument)! : throw new PartnerFileVersionUnknownException(version);
        }
        catch (Exception damaged) when (damaged is JsonException or KeyNotFoundException or FormatException or InvalidOperationException or DecoderFallbackException)
        {
            throw new PartnerFileUnreadableException();
        }
    }

    /// <summary>What the document says; the name, the address, the issuer and the administrator are refused as a declaration refuses them.</summary>
    private static PartnerCompanyExport ExportOf(PartnerCompanyDocument document)
    {
        var ((id, name, address, issuer, administrator), openings, unnamed) = (document.Company, document.Openings, document.UnnamedOpenings);
        if (!PartnerCompanyId.IsPartnerCompany(id) || unnamed < 0 || openings.Any(string.IsNullOrWhiteSpace) || openings.Distinct().Count() != openings.Count)
        {
            throw new PartnerFileUnreadableException();
        }

        return new(
            new FederatedCompany(PartnerCompany.At(new PartnerCompanyId(id), name, PortalAddress.Of(address)), new PartnerFederation(PartnerIssuer.Of(issuer), PartnerAdministrator.Of(administrator))),
            new ExportedOpenings([.. openings.Select(api => new ApiName(api))], unnamed));
    }
}

/// <summary>The document of <c>schemas/partner-company.v1.json</c>: any change of shape is another version.</summary>
internal sealed record PartnerCompanyDocument(int SchemaVersion, ExportedCompany Company, IReadOnlyList<string> Openings, int UnnamedOpenings);

/// <summary>The company in its document.</summary>
internal sealed record ExportedCompany(string Id, string Name, string Address, string Issuer, string Administrator);

/// <summary>The JSON of the document, generated at build time (Native AOT, no reflection): camel-case names, every key there, once, and no other.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(PartnerCompanyDocument))]
internal sealed partial class PartnerCompanyDocumentJson : JsonSerializerContext;
