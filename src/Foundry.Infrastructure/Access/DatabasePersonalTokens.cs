using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The personal tokens in the database of the instance's state, SQLite or PostgreSQL (A6.3): one row of <c>personal_tokens</c> each, found by
/// its fingerprint, holding the very JSON line the file mode appends (<see cref="FilePersonalTokens"/>).
/// </summary>
internal sealed class DatabasePersonalTokens(IStateDatabase database) : IPersonalTokenRepository
{
    private const string Insert = "INSERT INTO personal_tokens (id, fingerprint, person, line) VALUES (@id, @fingerprint, @person, @line)";
    private const string ByFingerprint = "SELECT id || ' ' || line FROM personal_tokens WHERE fingerprint = @fingerprint";
    private const string ByPerson = "SELECT id || ' ' || line FROM personal_tokens WHERE person = @person ORDER BY position";

    public async Task AddAsync(PersonalToken token, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(token);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken, ("@id", token.Key.Id.Text), ("@fingerprint", token.Key.Fingerprint.Value),
            ("@person", token.Grant.Label.Person.Key), ("@line", PersonalTokenLines.LineOf(token))).ConfigureAwait(false);
    }

    public async Task<PersonalToken?> FindAsync(TokenFingerprint fingerprint, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fingerprint);
        return (await TokensAsync(ByFingerprint, ("@fingerprint", fingerprint.Value), cancellationToken).ConfigureAwait(false)).SingleOrDefault();
    }

    public async Task<IReadOnlyList<PersonalToken>> OfAsync(PersonId person, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(person);
        return await TokensAsync(ByPerson, ("@person", person.Key), cancellationToken).ConfigureAwait(false);
    }

    private async Task<List<PersonalToken>> TokensAsync(string select, (string Name, object Value) parameter, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return [.. (await StateCommands.TextsAsync(connection, null, select, cancellationToken, parameter).ConfigureAwait(false)).Select(TokenOf)];
    }

    /// <summary>The token of a row, read as its identifier, a space and its line: the identifier names the row when its line does not read.</summary>
    private static PersonalToken TokenOf(string row)
    {
        var parts = row.Split(' ', 2);
        return PersonalTokenLines.TokenOf(parts[1], $"the row {parts[0]} of personal_tokens");
    }
}

/// <summary>
/// The last readings of the people who created a personal token, in the database of the instance's state (A6.1): one row of
/// <c>personal_token_people</c> each. The statement itself compares the dates, so that an older reading never replaces a more recent one.
/// </summary>
internal sealed class DatabasePersonReadings(IStateDatabase database) : IPersonReadingsGateway
{
    private const string Select = "SELECT document FROM personal_token_people WHERE person = @person";
    private const string Upsert = "INSERT INTO personal_token_people (person, read_at, document) VALUES (@person, @read_at, @document) "
        + "ON CONFLICT (person) DO UPDATE SET read_at = excluded.read_at, document = excluded.document WHERE personal_token_people.read_at <= excluded.read_at";
    private const string Update = "UPDATE personal_token_people SET read_at = @read_at, document = @document WHERE person = @person AND read_at <= @read_at";

    public async Task<PersonReading?> FindAsync(PersonId person, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(person);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return (await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@person", person.Key)).ConfigureAwait(false)).Select(document => PersonReadingDocuments.ReadingOf(document, person.Key)).SingleOrDefault();
    }

    public Task KeepAsync(PersonReading reading, CancellationToken cancellationToken) => WriteAsync(Upsert, reading, cancellationToken);

    public Task<bool> RefreshAsync(PersonReading reading, CancellationToken cancellationToken) => WriteAsync(Update, reading, cancellationToken);

    private async Task<bool> WriteAsync(string statement, PersonReading reading, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reading);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await StateCommands.ExecuteAsync(connection, null, statement, cancellationToken,
            ("@person", reading.Person.Id.Key), ("@read_at", reading.ReadAt.ToUnixTimeMilliseconds()), ("@document", PersonReadingDocuments.TextOf(reading))).ConfigureAwait(false) > 0;
    }
}
