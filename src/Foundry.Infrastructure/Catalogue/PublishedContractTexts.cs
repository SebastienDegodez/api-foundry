using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IApiContractTextsGateway"/>: asks the published query of Test design (the text of the contract read
/// from Microcks, translated into the text Catalogue reads) and the published query of Contract governance (the operations
/// it describes, translated field by field into the catalogue's own records). The composition of the two contexts lives
/// here, never in a use case.
/// </summary>
internal sealed class PublishedContractTexts(IDesignImportedContractTexts texts, IContractOperations descriptions, IDesignEventOperations events)
    : IApiContractTextsGateway
{
    /// <summary>Microcks not answering, or holding a text that is not a contract the catalogue reads, is the catalogue's <see cref="CatalogueContractUnavailableException"/>.</summary>
    public async ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await texts.TextOfAsync(api, cancellationToken) is { } published ? new ImportedContractText(published.Artifact, published.Content) : null;
        }
        catch (Exception unreadable) when (unreadable is MicrocksUnavailableException or ContractNotReadableException or ContractNotSupportedException)
        {
            throw new CatalogueContractUnavailableException(unreadable);
        }
    }

    /// <summary>Pure: the published query is read in memory, nothing is awaited.</summary>
    public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) =>
        ValueTask.FromResult(descriptions.Operations(content) is { } described ? Described(described) : null);

    /// <summary>
    /// The operations of an Events API, each named by its direction then its channel, its own key, with no id, no group and
    /// no field, and the text of its contract; none when Microcks serves none. Microcks not answering is the catalogue's <see cref="CatalogueContractUnavailableException"/>.
    /// </summary>
    public async ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            var served = await events.OperationsOfAsync(api, cancellationToken);
            return served.Count == 0
                ? null
                : new CatalogueOperationDescription([.. served.Select(name => new CatalogueOperation(name, null, null, []))]) { Text = (await events.ContractOfAsync(api, cancellationToken))?.Content };
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueContractUnavailableException(unavailable);
        }
    }

    private static CatalogueOperationDescription Described(ContractDescription described) =>
        new([.. described.Operations.Select(Operation)])
        {
            Description = described.Description,
            License = ApiLicense.Of(described.License?.Name, described.License?.Url) is { } license ? new CatalogueLicense(license.Name, license.Url) : null,
            Answers = [.. described.Operations.SelectMany(AnswersOf)],
        };

    /// <summary>The names of the fields of each response of the operation, the place <c>response 200</c> read back as its status (FR-602).</summary>
    private static IEnumerable<CatalogueAnswer> AnswersOf(DescribedOperation operation) =>
        operation.ResponseFields.GroupBy(field => MaskableField.StatusOf(field.Place)!, field => field.Name)
            .Select(answer => new CatalogueAnswer(operation.Key, answer.Key, [.. answer]));

    private static CatalogueOperation Operation(DescribedOperation operation) =>
        new(operation.Key, operation.Id, operation.Group, [.. operation.Fields.Select(Field)])
        {
            Description = operation.Description,
            Responses = operation.Responses,
            Security = operation.Security,
            CombinedParameters = CombinedParameters(operation.Fields),
        };

    private static List<string>? CombinedParameters(IReadOnlyList<DescribedField> fields) =>
        fields.Where(field => field.Type.Combined && field.Place is ("path" or "query")).Select(field => field.Name).ToList() is { Count: > 0 } combined ? combined : null;

    private static CatalogueField Field(DescribedField field) =>
        new(field.Name, field.Place, Type(field.Type), field.Required, Rules(field.Rules));

    private static CatalogueFieldType Type(DescribedType type) => new(type.Kind, type.Items, type.Format, type.Unit);

    private static CatalogueFieldRules Rules(DescribedRules rules) => new(
        rules.Values, Bound(rules.Minimum), Bound(rules.Maximum), rules.MinLength, rules.MaxLength, rules.Pattern, rules.MinItems, rules.MaxItems);

    private static CatalogueBound? Bound(DescribedBound? bound) => bound is null ? null : new(bound.Value, bound.Exclusive);
}
