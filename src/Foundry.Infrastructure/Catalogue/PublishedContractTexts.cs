using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IApiContractTextsGateway"/>: asks the published query of Test design (the text of the contract read
/// from Microcks, translated into the text Catalogue reads) and the published query of Contract governance (the operations
/// it describes, translated field by field into the catalogue's own records). The composition of the two contexts lives
/// here, never in a use case.
/// </summary>
internal sealed class PublishedContractTexts(IDesignImportedContractTexts texts, IContractOperations descriptions)
    : IApiContractTextsGateway
{
    public ImportedContractText? TextOf(ApiIdentity api) =>
        texts.TextOf(api) is { } published ? new ImportedContractText(published.Artifact, published.Content) : null;

    public CatalogueOperationDescription? Operations(string content) =>
        descriptions.Operations(content) is { } described ? Described(described) : null;

    /// <summary>Pure: the published query is read in memory, nothing is awaited.</summary>
    public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult(TextOf(api));

    /// <summary>Pure: the published query is read in memory, nothing is awaited.</summary>
    public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Operations(content));

    private static CatalogueOperationDescription Described(ContractDescription described) =>
        new([.. described.Operations.Select(Operation)]);

    private static CatalogueOperation Operation(DescribedOperation operation) =>
        new(operation.Key, operation.Id, operation.Group, [.. operation.Fields.Select(Field)]);

    private static CatalogueField Field(DescribedField field) =>
        new(field.Name, field.Place, Type(field.Type), field.Required, Rules(field.Rules));

    private static CatalogueFieldType Type(DescribedType type) => new(type.Kind, type.Items, type.Format, type.Unit);

    private static CatalogueFieldRules Rules(DescribedRules rules) => new(
        rules.Values, Bound(rules.Minimum), Bound(rules.Maximum), rules.MinLength, rules.MaxLength, rules.Pattern, rules.MinItems, rules.MaxItems);

    private static CatalogueBound? Bound(DescribedBound? bound) => bound is null ? null : new(bound.Value, bound.Exclusive);
}
