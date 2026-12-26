using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IClientContractsGateway"/> over the text of a contract the person holds (FR-401), without a Foundry
/// instance: whatever the version asked, that contract, at the version it gives, its servers left as they are, no mock being
/// there to aim at. Its title, version and operations are read by the published reader of Contract governance. A text that is
/// not an OpenAPI 3.x contract with a title and a version is refused with <see cref="HeldContractUnreadableException"/>, one
/// that refers to another document, found by the guard every contract passes (<see cref="ContractGuard"/>) and never followed,
/// with <see cref="HeldContractNotSelfContainedException"/>.
/// </summary>
internal sealed class HeldClientContract : IClientContractsGateway
{
    private readonly string content;
    private readonly IdentifiedContract contract;

    public HeldClientContract(IContractIdentities reader, string content)
    {
        if (ContractGuard.ReferenceLeaving(content) is { } reference)
        {
            throw new HeldContractNotSelfContainedException(reference);
        }
        this.content = content;
        contract = reader.Identify(content) is { } read && !string.IsNullOrWhiteSpace(read.Name) && !string.IsNullOrWhiteSpace(read.Version)
            ? read
            : throw new HeldContractUnreadableException();
    }

    /// <summary>The name the contract gives its API, its title.</summary>
    public ApiName Name => new(contract.Name);

    public Task<ServedClientContract?> ServedAsync(ApiName api, ApiVersion? version, CancellationToken cancellationToken) =>
        Task.FromResult<ServedClientContract?>(new ServedClientContract(
            new ApiIdentity(api, new ApiVersion(contract.Version)),
            content,
            new ClientOperations(contract.Operations.Select(operation =>
                new ClientOperation(operation.Id is { } id ? new ClientOperationId(id) : null, OperationAddress.Of(operation.Key)))))
        {
            Address = ApiAddress.Of(FirstServer()),
        });

    /// <summary>The first server at the root of the contract, the one Kiota has the code call; none when it has none.</summary>
    private string? FirstServer()
    {
        var stream = BoundedYamlStream.Create();
        stream.Load(new StringReader(content));
        return Member(stream.Documents[0].RootNode, "servers") is YamlSequenceNode { Children: [var first, ..] } ? (Member(first, "url") as YamlScalarNode)?.Value : null;
    }

    private static YamlNode? Member(YamlNode node, string name) =>
        node is YamlMappingNode mapping && mapping.Children.TryGetValue(new YamlScalarNode(name), out var value) ? value : null;
}
