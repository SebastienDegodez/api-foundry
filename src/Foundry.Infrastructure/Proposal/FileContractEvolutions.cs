using System.Security.Cryptography;
using System.Text;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The evolutions of contracts in the folder the replicas share (FR-204): one JSON document each,
/// <c>&lt;directory&gt;/.contract-evolutions/&lt;SHA-256 of the name of the API&gt;/&lt;id&gt;.json</c>, written beside then moved in place, never
/// through a link. Two replicas that keep the same evolution write the same document.
/// </summary>
internal sealed class FileContractEvolutions(string directory, Action<string>? skipped = null) : IContractEvolutionRepository
{
    private const string Extension = ".json";

    private readonly string folder = Path.Combine(Path.GetFullPath(directory), ".contract-evolutions");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task AddAsync(ContractEvolution evolution, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(evolution);
        var kept = FolderOf(evolution.File().Subject.Api.Name);
        var file = Path.Combine(kept, evolution.Id.Value + Extension);
        StoreFiles.RefuseLinks(file);
        Directory.CreateDirectory(kept);
        if (!File.Exists(file))
        {
            await StoreFiles.ReplaceAsync(file, Encoding.UTF8.GetBytes(StoredContractEvolution.TextOf(evolution)), cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task<IReadOnlyList<ContractEvolution>> AboutAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(apis);
        var evolutions = new List<ContractEvolution>();
        foreach (var file in apis.Select(FolderOf).Where(Directory.Exists).SelectMany(kept => Directory.EnumerateFiles(kept, "*" + Extension)))
        {
            StoreFiles.RefuseLinks(file);
            if (StoredContractEvolution.Read(await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false), skipped) is { } evolution)
            {
                evolutions.Add(evolution);
            }
        }

        return evolutions;
    }

    private string FolderOf(ApiName api) => Path.Combine(folder, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(api.Value))));

    public Task<IReadOnlyList<ContractEvolution>> ProposedByAsync(TeamSpaceId space, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task SaveAsync(ContractEvolution evolution, CancellationToken cancellationToken) => throw new NotSupportedException();
}
