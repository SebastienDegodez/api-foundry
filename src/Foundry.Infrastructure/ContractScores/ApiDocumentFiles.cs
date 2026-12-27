using System.Security.Cryptography;
using System.Text;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// The documents in the folder the replicas share, under <c>.catalogue/</c>: one file per API, named by the SHA-256 of its name (any
/// name gives a file name of its own, never a path), written beside then moved in place, never through a link.
/// </summary>
internal sealed class ApiDocumentFiles(string directory, string kind) : IApiDocuments
{
    private const string Extension = ".json";

    private readonly string folder = Path.Combine(Path.GetFullPath(directory), ".catalogue", kind);

    public async Task WriteAsync(ApiName api, string document, CancellationToken cancellationToken)
    {
        var file = FileOf(api);
        Directory.CreateDirectory(folder);
        StoreFiles.RefuseLinks(file);
        await StoreFiles.ReplaceAsync(file, Encoding.UTF8.GetBytes(document), cancellationToken);
    }

    public async Task<string?> OfAsync(ApiName api, CancellationToken cancellationToken)
    {
        var file = FileOf(api);
        if (!File.Exists(file))
        {
            return null;
        }

        StoreFiles.RefuseLinks(file);
        return await File.ReadAllTextAsync(file, cancellationToken);
    }

    public async Task<IReadOnlyList<string>> AmongAsync(IReadOnlyCollection<ApiName> apis, Action<string> unopened, CancellationToken cancellationToken)
    {
        List<string> documents = [];
        foreach (var api in apis)
        {
            try
            {
                if (await OfAsync(api, cancellationToken) is { } document)
                {
                    documents.Add(document);
                }
            }
            catch (Exception unread) when (unread is IOException or UnauthorizedAccessException)
            {
                // One file nobody can open, or a link, never hides those of the other APIs.
                unopened(unread.Message);
            }
        }

        return documents;
    }

    private string FileOf(ApiName api)
    {
        ArgumentNullException.ThrowIfNull(api);
        return Path.Combine(folder, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(api.Value))) + Extension);
    }
}
