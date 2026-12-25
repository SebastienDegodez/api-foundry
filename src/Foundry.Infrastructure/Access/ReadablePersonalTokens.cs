using System.Collections.Concurrent;
using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The personal tokens and the last readings of their people as the use cases reach them, whatever the storage (A6.3): what cannot be read
/// answers nobody (<see cref="PersonalTokensUnreadableException"/>), the operator told once until it is read again. A reading already
/// kept or found useless is not written again: a page asks many times between two readings of an identity.
/// </summary>
internal sealed class ReadablePersonalTokens(IPersonalTokenRepository tokens, IPersonReadingsGateway readings, Action<string>? tell = null)
    : IPersonalTokenRepository, IPersonReadingsGateway
{
    private const string Source = "the storage of the personal tokens";
    private const string Stopped = "No personal token is accepted nor created";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);
    private readonly ConcurrentDictionary<string, DateTimeOffset> refreshed = new(StringComparer.Ordinal);

    public Task AddAsync(PersonalToken token, CancellationToken cancellationToken) => WriteAsync(() => tokens.AddAsync(token, cancellationToken));

    public Task<PersonalToken?> FindAsync(TokenFingerprint fingerprint, CancellationToken cancellationToken) => ReadAsync(() => tokens.FindAsync(fingerprint, cancellationToken));

    public Task<IReadOnlyList<PersonalToken>> OfAsync(PersonId person, CancellationToken cancellationToken) => ReadAsync(() => tokens.OfAsync(person, cancellationToken));

    public Task<PersonReading?> FindAsync(PersonId person, CancellationToken cancellationToken) => ReadAsync(() => readings.FindAsync(person, cancellationToken));

    public Task KeepAsync(PersonReading reading, CancellationToken cancellationToken) => WriteAsync(() => readings.KeepAsync(reading, cancellationToken));

    public async Task RefreshAsync(PersonReading reading, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reading);
        var person = reading.Person.Id.Key;
        if (refreshed.TryGetValue(person, out var last) && last >= reading.ReadAt)
        {
            return;
        }

        await WriteAsync(() => readings.RefreshAsync(reading, cancellationToken)).ConfigureAwait(false);
        refreshed[person] = reading.ReadAt;
    }

    private Task<bool> WriteAsync(Func<Task> write) => ReadAsync(async () =>
    {
        await write().ConfigureAwait(false);
        return true;
    });

    private async Task<T> ReadAsync<T>(Func<Task<T>> read)
    {
        try
        {
            var answer = await read().ConfigureAwait(false);
            unread.Forget(Source);
            return answer;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or DbException)
        {
            unread.Tell(Source, error.Message);
            throw new PersonalTokensUnreadableException(error);
        }
    }
}
