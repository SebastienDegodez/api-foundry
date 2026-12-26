using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The SDK repositories given to Foundry in the folder the replicas share (EP-007):
/// <c>&lt;foundry.decisions.directory&gt;/.client-generation/sdk-repositories.jsonl</c>, one line per repository
/// (<see cref="SdkRepositoryLines"/>), appended under the exclusive lock of the file after the repositories it holds admitted
/// it under the same lock (<see cref="SdkRepositories.Admits"/>), so that two administrators never both give one repository;
/// one given again is appended again and read at the place of the first (<see cref="SdkRepositories"/>); never rewritten, never through a link.
/// </summary>
internal sealed class FileSdkRepositories(string directory, Action<string>? skipped = null) : ISdkRepositoryWriterGateway
{
    private readonly string file = Path.Combine(Path.GetFullPath(directory), ".client-generation", "sdk-repositories.jsonl");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<SdkRepositories> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(file))
        {
            return SdkRepositories.None;
        }

        StoreFiles.RefuseLinks(file);
        await using var stream = await StoreFiles.OpenAsync(file, FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken);
        return SdkRepositoryLines.RepositoriesOf(await LinesAsync(stream, cancellationToken), skipped);
    }

    public Task RecordAsync(SdkRepositoryId id, SdkRepository repository, CancellationToken cancellationToken) => AppendAsync(id, repository, again: false, cancellationToken);

    public Task GiveAgainAsync(SdkRepositoryId id, SdkRepository repository, CancellationToken cancellationToken) => AppendAsync(id, repository, again: true, cancellationToken);

    /// <summary>Appends the gift the repositories kept admit, or that of one they already keep when it is given <paramref name="again"/>.</summary>
    private async Task AppendAsync(SdkRepositoryId id, SdkRepository repository, bool again, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(repository);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await using var stream = await StoreFiles.OpenAsync(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, cancellationToken);
            if (!SdkRepositoryLines.RepositoriesOf(await LinesAsync(stream, cancellationToken), skipped).Admits(repository) && !again)
            {
                return;
            }

            var line = Encoding.UTF8.GetBytes(SdkRepositoryLines.LineOf(id, repository) + "\n");
            stream.Seek(0, SeekOrigin.End);
            await stream.WriteAsync(line, cancellationToken);
            await stream.FlushAsync(cancellationToken);
            stream.Flush(flushToDisk: true);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The lines that are not blank, read from the start; a line torn by a crash is skipped as unreadable.</summary>
    private static async Task<List<string>> LinesAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, new UTF8Encoding(false, false), detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        var text = await reader.ReadToEndAsync(cancellationToken);
        return [.. text.Split('\n').Where(line => !string.IsNullOrWhiteSpace(line))];
    }
}
