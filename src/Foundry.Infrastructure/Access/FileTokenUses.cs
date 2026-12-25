using System.Text;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The last uses of the personal tokens in the folder the replicas share (A6.4): one file
/// <c>.access/personal-token-uses/&lt;fingerprint of the token&gt;</c> each, holding the instant, rewritten in place under its exclusive lock, so
/// that the replicas write once an hour together. A file a crash cut short tells no use, and the next one takes its place.
/// </summary>
internal sealed class FileTokenUses(string directory, Action<string>? tell = null) : ITokenUseStore
{
    private readonly string folder = Path.Combine(Path.GetFullPath(directory), ".access", "personal-token-uses");
    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, "The last use of a personal token is not shown");

    public async Task<DateTimeOffset?> KeepAsync(TokenUse use, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(use);
        Directory.CreateDirectory(folder);
        await using var stream = await StoreFiles.OpenAsync(FileOf(use.Token), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, cancellationToken);
        var kept = InstantOf(await TextOfAsync(stream, cancellationToken));
        if (!use.Replaces(kept))
        {
            return kept;
        }

        stream.SetLength(0);
        await stream.WriteAsync(Encoding.UTF8.GetBytes(StoreFiles.InstantText(use.At)), cancellationToken);
        await stream.FlushAsync(cancellationToken);
        return use.At;
    }

    public async Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset>> LastOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var uses = new Dictionary<TokenFingerprint, DateTimeOffset>();
        foreach (var token in tokens.Where(token => File.Exists(FileOf(token))))
        {
            await using var stream = await StoreFiles.OpenAsync(FileOf(token), FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken);
            if (InstantOf(await TextOfAsync(stream, cancellationToken)) is { } last)
            {
                uses[token] = last;
                continue;
            }

            unread.Tell(Path.GetFileName(FileOf(token)), "it holds no instant");
        }

        return uses;
    }

    private static DateTimeOffset? InstantOf(string text)
    {
        try
        {
            return StoreFiles.Instant(text);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static async Task<string> TextOfAsync(FileStream stream, CancellationToken cancellationToken)
    {
        using var read = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        return await read.ReadToEndAsync(cancellationToken);
    }

    private string FileOf(TokenFingerprint token) => Path.Combine(folder, token.Value);
}
