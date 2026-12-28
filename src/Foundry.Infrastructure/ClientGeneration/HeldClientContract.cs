using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IClientContractsGateway"/> over the text of a contract the person holds (FR-401), without a Foundry
/// instance: whatever the version asked, that contract, at the version it gives, its servers left as they are, no mock being
/// there to aim at. Its title, version and operations are read by the published reader of Contract governance from the very text
/// Kiota is given (<see cref="HeldContractTree"/>). A text that is
/// not an OpenAPI 3.x contract with a title and a version is refused with <see cref="HeldContractUnreadableException"/>, one
/// that refers to another document, never followed, with <see cref="HeldContractNotSelfContainedException"/>.
/// </summary>
internal sealed class HeldClientContract : IClientContractsGateway
{
    private readonly string content;
    private readonly IdentifiedContract contract;
    private readonly ApiAddress? address;

    public HeldClientContract(IContractIdentities reader, string text)
    {
        var tree = HeldContractTree.Of(text);
        if (tree.ReferenceLeaving() is { } reference)
        {
            throw new HeldContractNotSelfContainedException(reference);
        }
        content = tree.Text();
        address = ApiAddress.Of(tree.FirstServer());
        contract = reader.Identify(content) is { } read && !string.IsNullOrWhiteSpace(read.Name) && !string.IsNullOrWhiteSpace(read.Version)
            ? read
            : throw new HeldContractUnreadableException();
    }

    /// <summary>The name the contract gives its API, its title.</summary>
    public ApiName Name => new(contract.Name.Trim());

    /// <summary>Every language: no instance is there to choose.</summary>
    public Task<OfferedLanguages> OfferedAsync(CancellationToken cancellationToken) => Task.FromResult(OfferedLanguages.All);

    public Task<ServedClientContract?> ServedAsync(ApiName api, ApiVersion? version, CancellationToken cancellationToken) =>
        Task.FromResult<ServedClientContract?>(new ServedClientContract(
            new ApiIdentity(api, new ApiVersion(contract.Version)),
            content,
            new ClientOperations(contract.Operations.Select(operation =>
                new ClientOperation(operation.Id is { } id ? new ClientOperationId(id) : null, OperationAddress.Of(operation.Key)))))
        {
            Address = address,
        });
}
