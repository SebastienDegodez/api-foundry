using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Contract governance's port <see cref="IImportedContractTexts"/> answered by Test design's published query
/// <see cref="IDesignImportedContractTexts"/> (§11 Isolation): the text of an imported contract, translated from its plain
/// record (<see cref="PublishedImportedContractText"/>) into Contract governance's own <see cref="ContractText"/>.
/// </summary>
internal sealed class DesignImportedContractTexts(IDesignImportedContractTexts texts) : IImportedContractTexts
{
    public ContractText? TextOf(ApiIdentity api) =>
        texts.TextOf(api) is { } published ? new ContractText(published.Artifact, published.Content) : null;

    public async ValueTask<ContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await texts.TextOfAsync(api, cancellationToken) is { } published ? new ContractText(published.Artifact, published.Content) : null;
}
