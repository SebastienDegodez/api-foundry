using System.Security.Cryptography;
using System.Text;
using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// The last score of each API in the folder the replicas share, under <c>.catalogue/scores/</c>: one document per API, named by
/// the SHA-256 of its name (any name gives a file name of its own, never a path), written beside then moved in place, never
/// through a link.
/// </summary>
internal sealed class FileScoreStore(string directory, Action<string>? skipped = null) : IScoreStoreGateway
{
    private const string Extension = ".json";

    private readonly string folder = Path.Combine(Path.GetFullPath(directory), ".catalogue", "scores");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task WriteAsync(ScoreHistory history, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(history);
        var file = FileOf(history.Last.Origin.Text.Api.Name);
        Directory.CreateDirectory(folder);
        StoreFiles.RefuseLinks(file);
        await StoreFiles.ReplaceAsync(file, Encoding.UTF8.GetBytes(KeptScoreDocument.TextOf(history)), cancellationToken);
    }

    public async Task<ScoreHistory?> OfAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        var file = FileOf(api);
        if (!File.Exists(file))
        {
            return null;
        }

        return await ReadAsync(file, cancellationToken);
    }

    public async Task<IReadOnlyList<KeptScore>> LastOfAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(apis);
        List<KeptScore> kept = [];
        foreach (var api in apis)
        {
            try
            {
                if (await OfAsync(api, cancellationToken) is { } history)
                {
                    kept.Add(history.Last);
                }
            }
            catch (Exception unread) when (unread is IOException or UnauthorizedAccessException)
            {
                // One file nobody can open, or a link, never hides the scores of the other APIs.
                skipped("Ignored the score of a contract: " + unread.Message);
            }
        }

        return kept;
    }

    private async Task<ScoreHistory?> ReadAsync(string file, CancellationToken cancellationToken)
    {
        StoreFiles.RefuseLinks(file);
        return KeptScoreDocument.Read(await File.ReadAllTextAsync(file, cancellationToken), skipped);
    }

    private string FileOf(ApiName api) => Path.Combine(folder, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(api.Value))) + Extension);
}
