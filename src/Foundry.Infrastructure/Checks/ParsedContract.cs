using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The contract a proposal is designed from, read with Microsoft.OpenApi behind <see cref="ContractGuard"/> (nothing that
/// leaves the document is followed): the OpenAPI validity check, the operation keys check and the bodies check of E1.10.
/// Without a contract, the first two fail on <see cref="FindingReason.ContractMissing"/>.
/// </summary>
internal sealed class ParsedContract
{
    private readonly SourceContract? source;
    private readonly OpenApiDocument? document;
    private readonly IReadOnlyList<string> messages;

    private ParsedContract(SourceContract? source, OpenApiDocument? document, IReadOnlyList<string> messages)
    {
        this.source = source;
        this.document = document;
        this.messages = messages;
    }

    internal static ParsedContract Of(SourceContract? source)
    {
        if (source is null)
        {
            return new ParsedContract(null, null, []);
        }

        try
        {
            var guarded = ContractGuard.Guarded(new ContractDocument(source.Path.Value, source.Content.Value));
            var settings = new OpenApiReaderSettings { LoadExternalRefs = false };
            settings.AddYamlReader();
            var result = OpenApiDocument.Parse(guarded, "yaml", settings);
            var messages = (result.Diagnostic?.Errors ?? []).Select(error => error.ToString()).ToList();
            if (result.Document is null && messages.Count == 0)
            {
                messages.Add("not an OpenAPI document");
            }

            return new ParsedContract(source, result.Document, messages);
        }
        catch (Exception)
        {
            return new ParsedContract(source, null, ["not an OpenAPI 3 document, or one the checks refuse to read"]);
        }
    }

    internal CheckResult Validity() =>
        new(DeliveryCheck.OpenapiValid, source is null ? Missing() : [.. messages.Select(message => new CheckFinding(FindingReason.OpenApiInvalid, Path(), message))]);

    internal CheckResult OperationKeys(IReadOnlyList<ApiExamplesFile> files)
    {
        if (source is null || document is null)
        {
            return new CheckResult(DeliveryCheck.OperationKeysConform, Missing());
        }

        var declared = (document.Paths ?? [])
            .SelectMany(path => (path.Value.Operations ?? []).Select(operation => operation.Key.Method.ToUpperInvariant() + " " + path.Key))
            .ToHashSet(StringComparer.Ordinal);
        return new CheckResult(DeliveryCheck.OperationKeysConform, [.. files.SelectMany(file => file.OperationKeys()
            .Where(key => !declared.Contains(key))
            .Select(key => new CheckFinding(FindingReason.UnknownOperation, file.Path, key)))]);
    }

    /// <summary>The bodies of the files against the schemas of the contract (<see cref="BodyConformance"/>).</summary>
    internal CheckResult Bodies(IReadOnlyList<ApiExamplesFile> files) => BodyConformance.Check(document, files);

    private ValueList<CheckFinding> Missing() => [new CheckFinding(FindingReason.ContractMissing, Path(), string.Empty)];

    private string Path() => source?.Path.Value ?? string.Empty;
}
