using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.Catalogue;

/// <summary>The Foundry instance the command line describes operations from (P5.3, P5.4): the pages of the operations of a contract, as a pass kept it.</summary>
internal sealed class DescribedInstance(ApiIdentity api, CatalogueOperationDescription kept) : IOperationDescriptionsGateway, IOperationSignaturesGateway
{
    public ApiOwner Owner { get; set; } = ApiOwner.Common();

    /// <summary>What the page of an operation says instead.</summary>
    public Func<ServedDescription, ServedDescription> Altered { get; set; } = served => served;

    public static async Task<DescribedInstance> OfAsync(ApiIdentity api, string contract)
    {
        var texts = new PublishedContractTexts(null!, new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance);
        return new DescribedInstance(api, (await texts.OperationsAsync(contract, TestContext.Current.CancellationToken))!);
    }

    public Task<ServedDescription> ServedAsync(ApiName name, OperationId operation, CancellationToken cancellationToken)
    {
        var found = kept.Operations.FirstOrDefault(candidate => candidate.Id == operation.Text) ?? throw new OperationNotFoundException(name, operation.Text);
        return Task.FromResult(Altered(new ServedDescription(api.Version, new CallableApi(Owner, null), Signature(found), found.Fields)
        {
            Description = found.Description,
            Answers = OperationAnswerViewModel.Of(found, kept.Answers),
        }));
    }

    public Task<ServedSignatures> ServedAsync(ApiName name, CancellationToken cancellationToken) =>
        Task.FromResult(new ServedSignatures(api.Version, new CataloguedApi(Owner, ApiProtocol.Rest), [.. kept.Operations.Select(operation => new GroupedSignature(operation.Group, Signature(operation)))]));

    private static OperationSignature Signature(CatalogueOperation operation) => new(
        new OperationName(new OperationKey(operation.Key), operation.Id is { } id ? new OperationId(id) : null),
        new CallableFields(operation.Fields.Select(Callable)));

    private static CallableField Callable(CatalogueField field) => new(
        new CallableSpot(Enum.Parse<CallPlace>(field.Place, ignoreCase: true), field.Name),
        new CallableRule(field.Required, new CallableType(new CallableKind(field.Type.Kind, field.Type.Items), new CallableValues([], new CallableRange(null, null)))));
}
