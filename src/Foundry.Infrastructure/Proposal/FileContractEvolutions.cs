using System.Security.Cryptography;
using System.Text;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The evolutions of contracts in the folder the replicas share (FR-204): one JSON document each,
/// <c>&lt;directory&gt;/.contract-evolutions/&lt;SHA-256 of the name of the API&gt;/&lt;id&gt;.json</c>, written beside then moved in place, never
/// through a link; a decision replaces the document it was made on, under the lock of its <c>.lock</c> file, or is refused. Two replicas that keep the same evolution write the same document.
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

    public Task<IReadOnlyList<ContractEvolution>> AboutAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(apis);
        return ReadAsync(apis.Select(FolderOf).Where(Directory.Exists), cancellationToken);
    }

    public async Task<IReadOnlyList<ContractEvolution>> ProposedByAsync(TeamSpaceId space, CancellationToken cancellationToken) =>
        [.. (await ReadAsync(Directory.Exists(folder) ? Directory.EnumerateDirectories(folder) : [], cancellationToken).ConfigureAwait(false)).Where(evolution => evolution.IsProposedBy(space))];

    public async Task SaveAsync(ContractEvolution evolution, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(evolution);
        var file = Path.Combine(FolderOf(evolution.File().Subject.Api.Name), evolution.Id.Value + Extension);
        StoreFiles.RefuseLinks(file);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var exclusive = await StoreFiles.OpenAsync(file + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, cancellationToken).ConfigureAwait(false);
            if (await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false) != StoredContractEvolution.FormerOf(evolution))
            {
                throw new ProposalChangedMeanwhileException();
            }

            await StoreFiles.ReplaceAsync(file, Encoding.UTF8.GetBytes(StoredContractEvolution.TextOf(evolution)), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<IReadOnlyList<ContractEvolution>> ReadAsync(IEnumerable<string> folders, CancellationToken cancellationToken)
    {
        var evolutions = new List<ContractEvolution>();
        foreach (var file in folders.SelectMany(kept => Directory.EnumerateFiles(kept, "*" + Extension)))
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
}
