using System.Text;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The personal tokens in the folder the replicas share (A6.3): <c>&lt;foundry.decisions.directory&gt;/.access/personal-tokens.jsonl</c>, one
/// line per token (<see cref="PersonalTokenLines"/>), read again at each call, so that what one replica keeps holds on every other.
/// </summary>
internal sealed class FilePersonalTokens(string directory) : IPersonalTokenRepository
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".access", "personal-tokens.jsonl"));

    public Task AddAsync(PersonalToken token, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(token);
        return file.AppendAsync(_ => PersonalTokenLines.LineOf(token), cancellationToken);
    }

    public async Task<PersonalToken?> FindAsync(TokenFingerprint fingerprint, CancellationToken cancellationToken) =>
        (await AllAsync(cancellationToken)).FirstOrDefault(token => token.Key.Fingerprint == fingerprint);

    public async Task<IReadOnlyList<PersonalToken>> OfAsync(PersonId person, CancellationToken cancellationToken) =>
        [.. (await AllAsync(cancellationToken)).Where(token => token.Grant.Label.Person == person)];

    /// <summary>Every token, all of them read: a damaged line closes them all, as nobody can tell whose it is.</summary>
    private async Task<List<PersonalToken>> AllAsync(CancellationToken cancellationToken) =>
        [.. (await file.ReadAsync(cancellationToken)).Select(PersonalTokenLines.TokenOf)];
}

/// <summary>
/// The last readings of the people who created a personal token, in the folder the replicas share (A6.1): one file
/// <c>.access/personal-token-people/&lt;key of the person&gt;.json</c> each, rewritten in place under its exclusive lock, so that an older
/// reading never replaces a more recent one another replica keeps meanwhile.
/// </summary>
internal sealed class FilePersonReadings(string directory) : IPersonReadingsGateway
{
    private readonly string folder = Path.Combine(Path.GetFullPath(directory), ".access", "personal-token-people");

    public async Task<PersonReading?> FindAsync(PersonId person, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(person);
        var file = FileOf(person);
        if (!File.Exists(file))
        {
            return null;
        }

        await using var stream = await StoreFiles.OpenAsync(file, FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken);
        return PersonReadingDocuments.ReadingOf(await TextOfAsync(stream, cancellationToken));
    }

    public Task KeepAsync(PersonReading reading, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reading);
        Directory.CreateDirectory(folder);
        return WriteAsync(FileOf(reading.Person.Id), reading, cancellationToken);
    }

    public Task RefreshAsync(PersonReading reading, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reading);
        var file = FileOf(reading.Person.Id);
        return File.Exists(file) ? WriteAsync(file, reading, cancellationToken) : Task.CompletedTask;
    }

    private static async Task WriteAsync(string file, PersonReading reading, CancellationToken cancellationToken)
    {
        await using var stream = await StoreFiles.OpenAsync(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, cancellationToken);
        if (ReadAtOf(await TextOfAsync(stream, cancellationToken)) > reading.ReadAt)
        {
            return;
        }

        stream.SetLength(0);
        await stream.WriteAsync(Encoding.UTF8.GetBytes(PersonReadingDocuments.TextOf(reading)), cancellationToken);
        await stream.FlushAsync(cancellationToken);
        stream.Flush(flushToDisk: true);
    }

    /// <summary>When the reading kept was made; one a crash cut short, or damaged, is older than any: what the provider just said takes its place.</summary>
    private static DateTimeOffset ReadAtOf(string kept)
    {
        try
        {
            return PersonReadingDocuments.ReadingOf(kept).ReadAt;
        }
        catch (InvalidDataException)
        {
            return DateTimeOffset.MinValue;
        }
    }

    private static async Task<string> TextOfAsync(FileStream stream, CancellationToken cancellationToken)
    {
        using var read = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        return await read.ReadToEndAsync(cancellationToken);
    }

    private string FileOf(PersonId person) => Path.Combine(folder, person.Key + ".json");
}
