using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.FoundryInstances;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IImportedSdkContractsGateway"/> (EP-007): asks the Foundry instance, with the identity of the caller, a
/// person or the CI of the SDK repository, which contract it imported
/// (<c>GET /api/portal/apis/{name}/sdk-repositories/{language}/contract</c>), then the bytes git holds
/// (<c>GET …/contract/{commit}</c>), which it reads as UTF-8 and points at the mock (<c>pointedAt</c>, none when the text is no contract), as the
/// contract of the initialisation was. A text it cannot read is <see cref="SdkContractUnreadableException"/>; no contract
/// imported yet, <see cref="SdkContractNotImportedException"/>; any other refusal of the instance passes as it is.
/// </summary>
internal sealed class PortalSdkContracts(FoundryInstance foundry, Func<string, MockAddress, string?> pointedAt) : IImportedSdkContractsGateway
{
    public async Task<SdkContractViewModel> DescribedAsync(SdkTarget target, ContractReference? reference, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        var (described, guides) = await AskedAsync(target, reference, cancellationToken).ConfigureAwait(false);
        return new SdkContractViewModel(described.Path("api").AsText(string.Empty), described.Path("version").AsText(string.Empty), described.Path("repository").AsText(string.Empty),
            described.Path("commit").AsText(string.Empty), described.Path("mock").AsText(string.Empty))
        {
            Guides = [.. guides.Select(GuidedOf)],
        };
    }

    private static SdkGuidedChangeViewModel GuidedOf(JsonTree guide) => new(
        guide.Path("operation").AsText(string.Empty), guide.Path("part").AsText(string.Empty), [.. guide.Path("location").Elements().Select(name => name.AsText(string.Empty))],
        guide.Path("kind").AsText(string.Empty), guide.Path("value").AsText(string.Empty), guide.Path("sign").AsText(string.Empty));

    private async Task<(JsonTree Contract, IReadOnlyList<JsonTree> Guides)> AskedAsync(SdkTarget target, ContractReference? reference, CancellationToken cancellationToken)
    {
        try
        {
            return await foundry.SdkContractAsync((target.Api.Value, target.Language.Value), reference?.Repository.Value, reference?.Commit.Value, cancellationToken).ConfigureAwait(false);
        }
        catch (FoundryRefusedException refused) when (reference is null && refused.Reason == SdkContractNotImportedException.Reason)
        {
            throw new SdkContractNotImportedException(target.Api);
        }
    }

    public async Task<SdkContract> ContractAsync(SdkTarget target, SdkContractViewModel described, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(described);
        var bytes = await foundry.SdkContractFileAsync((target.Api.Value, target.Language.Value), described.Repository, described.Commit, cancellationToken).ConfigureAwait(false);
        var mock = MockAddress.Served(described.Mock) ?? throw new SdkContractUnreadableException(target.Api);
        using var text = new StreamReader(new MemoryStream(bytes), Encoding.UTF8);
        var contract = pointedAt(await text.ReadToEndAsync(cancellationToken).ConfigureAwait(false), mock) ?? throw new SdkContractUnreadableException(target.Api);
        return new SdkContract(new ApiIdentity(target.Api, new ApiVersion(described.Version)), contract);
    }
}
