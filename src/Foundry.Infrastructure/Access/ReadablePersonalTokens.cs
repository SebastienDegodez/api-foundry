using System.Collections.Concurrent;
using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The personal tokens and the last readings of their people as the use cases reach them, whatever the storage (A6.3): what cannot be read
/// answers nobody (<see cref="PersonalTokensUnreadableException"/>), the operator told once: of a storage out of reach until it answers
/// again, of a damaged line, row or document once for its place. A reading this replica saw kept is not written again: a page asks many
/// times between two readings of an identity. One that found nothing to replace is asked again, as a token may be created meanwhile from
/// an older reading, on any replica.
/// </summary>
internal sealed class ReadablePersonalTokens(IPersonalTokenRepository tokens, IPersonReadingsGateway readings, Action<string>? tell = null)
    : IPersonalTokenRepository, IPersonReadingsGateway, ICreatedTokens
{
    private const string OfTokens = "the storage of the personal tokens";
    private const string OfReadings = "the storage of the last readings of their people";
    private const string Stopped = "Personal tokens are refused";
    private const string Damaged = "it is damaged, or written by a later version";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);
    private readonly ConcurrentDictionary<string, DateTimeOffset> refreshed = new(StringComparer.Ordinal);

    public Task AddAsync(PersonalToken token, CancellationToken cancellationToken) => WriteAsync(OfTokens, () => tokens.AddAsync(token, cancellationToken));

    public Task<PersonalToken?> FindAsync(TokenFingerprint fingerprint, CancellationToken cancellationToken) => ReadAsync(OfTokens, () => tokens.FindAsync(fingerprint, cancellationToken));

    public Task<PersonalToken?> FindAsync(PersonalTokenId id, CancellationToken cancellationToken) => ReadAsync(OfTokens, () => tokens.FindAsync(id, cancellationToken));

    public Task<IReadOnlyList<PersonalToken>> AllAsync(CancellationToken cancellationToken) => ReadAsync(OfTokens, () => tokens.AllAsync(cancellationToken));

    public Task SaveAsync(PersonalToken revoked, CancellationToken cancellationToken) => WriteAsync(OfTokens, () => tokens.SaveAsync(revoked, cancellationToken));

    public Task<IReadOnlyList<PersonalToken>> OfAsync(PersonId person, CancellationToken cancellationToken) => ReadAsync(OfTokens, () => tokens.OfAsync(person, cancellationToken));

    public Task<PersonReading?> FindAsync(PersonId person, CancellationToken cancellationToken) => ReadAsync(OfReadings, () => readings.FindAsync(person, cancellationToken));

    public Task KeepAsync(PersonReading reading, CancellationToken cancellationToken) => WriteAsync(OfReadings, () => readings.KeepAsync(reading, cancellationToken));

    public async Task<bool> RefreshAsync(PersonReading reading, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reading);
        var person = reading.Person.Id.Key;
        if (refreshed.TryGetValue(person, out var last) && last >= reading.ReadAt)
        {
            return false;
        }

        var kept = await ReadAsync(OfReadings, () => readings.RefreshAsync(reading, cancellationToken)).ConfigureAwait(false);
        if (kept)
        {
            refreshed[person] = reading.ReadAt;
        }

        return kept;
    }

    private Task<bool> WriteAsync(string source, Func<Task> write) => ReadAsync(source, async () =>
    {
        await write().ConfigureAwait(false);
        return true;
    });

    private async Task<T> ReadAsync<T>(string source, Func<Task<T>> read)
    {
        try
        {
            var answer = await read().ConfigureAwait(false);
            unread.Forget(source);
            return answer;
        }
        catch (InvalidDataException damage)
        {
            // Its message is the place of the damage: what reads elsewhere meanwhile does not repair it.
            unread.Tell(damage.Message, Damaged);
            throw new PersonalTokensUnreadableException(damage);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or DbException)
        {
            unread.Tell(source, error.Message);
            throw new PersonalTokensUnreadableException(error);
        }
    }
}
