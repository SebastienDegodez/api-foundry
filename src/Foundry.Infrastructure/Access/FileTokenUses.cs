using System.Text;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The last uses of the personal tokens, or of the agents, in the folder the replicas share (A6.4): one file
/// <c>.access/personal-token-uses/&lt;fingerprint of the token&gt;</c> each, holding the instant, rewritten in place under its exclusive lock, so
/// that the replicas write once an hour together. A file a crash cut short tells no use, and the next one takes its place.
/// </summary>
internal sealed class FileTokenUses(string directory, string uses = "personal-token-uses") : ITokenUseStore
{
    private readonly string folder = Path.Combine(Path.GetFullPath(directory), ".access", uses);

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

    public async Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset?>> LastOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var uses = new Dictionary<TokenFingerprint, DateTimeOffset?>();
        if (!Path.Exists(folder))
        {
            return uses;
        }

        // Listed first: a folder that does not open is told as such, not as tokens that never served.
        var used = Directory.EnumerateFiles(folder).Select(Path.GetFileName).ToHashSet(StringComparer.Ordinal);
        var giveUp = DateTime.UtcNow + StoreFiles.LockPatience;
        foreach (var token in tokens.Where(token => used.Contains(token.Value)))
        {
            uses[token] = await LastOfAsync(token, giveUp - DateTime.UtcNow, cancellationToken);
        }

        return uses;
    }

    /// <summary>The last use of one token, none when its file does not open or holds no instant. The files wait for their locks no longer all together than one does alone.</summary>
    private async Task<DateTimeOffset?> LastOfAsync(TokenFingerprint token, TimeSpan patience, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await StoreFiles.OpenAsync(FileOf(token), FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken, patience);
            return InstantOf(await TextOfAsync(stream, cancellationToken));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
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
