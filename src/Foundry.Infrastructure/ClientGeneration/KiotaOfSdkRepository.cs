using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The Kiota that generates an SDK repository again (EP-007): the one the command line carries when the repository pins its
/// version, so that nothing is installed; the one of the PATH otherwise, as an SDK repository keeps the version it was created
/// with and its CI compares the code with that version's.
/// </summary>
internal sealed class KiotaOfSdkRepository(IClientGeneratorGateway carried, IClientGeneratorGateway installed, ISdkCheckoutGateway checkout) : IClientGeneratorGateway
{
    public async Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken) =>
        await (await ChosenAsync(cancellationToken)).VersionAsync(cancellationToken);

    public async Task<ClientGeneratorRun> RunAsync(ClientGeneratorSettings settings, string repository, CancellationToken cancellationToken) =>
        await (await ChosenAsync(cancellationToken)).RunAsync(settings, repository, cancellationToken);

    private async Task<IClientGeneratorGateway> ChosenAsync(CancellationToken cancellationToken)
    {
        var pinned = (await checkout.ReadAsync(cancellationToken)).Toolchain.Generator;
        return await carried.VersionAsync(cancellationToken) == pinned ? carried : installed;
    }
}
