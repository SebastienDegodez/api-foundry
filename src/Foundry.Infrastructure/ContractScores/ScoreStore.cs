using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>The last score of the contract of each API and why it moved, one document per API (<see cref="KeptScoreDocument"/>).</summary>
internal sealed class ScoreStore(IApiDocuments documents, Action<string>? skipped = null) : IScoreStoreGateway
{
    /// <summary>The folder of the documents, and their table.</summary>
    internal const string Folder = "scores", Table = "contract_scores";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task WriteAsync(ScoreHistory history, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(history);
        await documents.WriteAsync(history.Last.Origin.Text.Api.Name, KeptScoreDocument.TextOf(history), cancellationToken);
    }

    public async Task<ScoreHistory?> OfAsync(ApiName api, CancellationToken cancellationToken) =>
        await documents.OfAsync(api, cancellationToken) is { } document ? KeptScoreDocument.Read(document, skipped) : null;

    public async Task<IReadOnlyList<KeptScore>> LastOfAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) =>
        [.. (await documents.AmongAsync(apis, reason => skipped("Ignored the score of a contract: " + reason), cancellationToken)).Values
            .Select(document => KeptScoreDocument.Read(document, skipped)).OfType<ScoreHistory>().Select(history => history.Last)];
}
