using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractScores.Contributions;

/// <summary>What Foundry and Microcks add to each API and how it moved, one document per API (<see cref="KeptContributionDocument"/>).</summary>
internal sealed class ContributionStore(IApiDocuments documents, Action<string>? skipped = null) : IContributionStoreGateway
{
    /// <summary>The folder of the documents, and their table.</summary>
    internal const string Folder = "contributions", Table = "api_contributions";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task WriteAsync(ApiName api, ContributionHistory history, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(history);
        await documents.WriteAsync(api, KeptContributionDocument.TextOf(api, history), cancellationToken);
    }

    public async Task<ContributionHistory?> OfAsync(ApiName api, CancellationToken cancellationToken) =>
        await documents.OfAsync(api, cancellationToken) is { } document ? KeptContributionDocument.Read(document, skipped)?.History : null;

    public async Task<IReadOnlyDictionary<ApiName, Contribution>> LastOfAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) =>
        (await documents.AmongAsync(apis, reason => skipped("Ignored what is added to an API: " + reason), cancellationToken)).Values
            .Select(document => KeptContributionDocument.Read(document, skipped)).OfType<KeptContribution>()
            .DistinctBy(kept => kept.Api).ToDictionary(kept => kept.Api, kept => kept.History.Last);
}
