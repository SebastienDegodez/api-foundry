using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The personal tokens in the database of the instance's state, SQLite or PostgreSQL (A6.3): one row of <c>personal_tokens</c> each, found by
/// its fingerprint, holding the very JSON line the file mode appends (<see cref="FilePersonalTokens"/>), and beside it that of its revocation,
/// read with it at each call.
/// </summary>
internal sealed class DatabasePersonalTokens(IStateDatabase database) : IPersonalTokenRepository
{
    private const string Insert = "INSERT INTO personal_tokens (id, fingerprint, person, line) VALUES (@id, @fingerprint, @person, @line)";
    private const string Revoke = "UPDATE personal_tokens SET revocation = @revocation WHERE id = @id AND revocation IS NULL";

    // A row in one text: neither the identifier nor a JSON line holds an end of line. The third line is there once the column holds
    // anything: an empty text is a damaged revocation, not a token nobody revoked.
    private const string Row = "SELECT id || '\n' || line || COALESCE('\n' || revocation, '') FROM personal_tokens";
    private const string ByFingerprint = Row + " WHERE fingerprint = @fingerprint";
    private const string ById = Row + " WHERE id = @id";
    private const string ByPerson = Row + " WHERE person = @person ORDER BY position";
    private const string Every = Row + " ORDER BY position";

    public async Task AddAsync(PersonalToken token, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(token);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken, ("@id", token.Key.Id.Text), ("@fingerprint", token.Key.Fingerprint.Value),
            ("@person", token.Grant.Label.Person.Key), ("@line", PersonalTokenLines.LineOf(token))).ConfigureAwait(false);
    }

    /// <summary>The statement itself keeps the first revocation: of two administrators at once, one name is told.</summary>
    public async Task SaveAsync(PersonalToken revoked, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(revoked);
        if (revoked.Revocation is not { } revocation)
        {
            return;
        }

        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Revoke, cancellationToken,
            ("@id", revoked.Key.Id.Text), ("@revocation", TokenRevocationLines.LineOf(revoked.Key.Id, revocation))).ConfigureAwait(false);
    }

    public async Task<PersonalToken?> FindAsync(TokenFingerprint fingerprint, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fingerprint);
        return (await TokensAsync(ByFingerprint, cancellationToken, ("@fingerprint", fingerprint.Value)).ConfigureAwait(false)).SingleOrDefault();
    }

    public async Task<PersonalToken?> FindAsync(PersonalTokenId id, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        return (await TokensAsync(ById, cancellationToken, ("@id", id.Text)).ConfigureAwait(false)).SingleOrDefault();
    }

    public async Task<IReadOnlyList<PersonalToken>> OfAsync(PersonId person, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(person);
        return await TokensAsync(ByPerson, cancellationToken, ("@person", person.Key)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<PersonalToken>> AllAsync(CancellationToken cancellationToken) => await TokensAsync(Every, cancellationToken).ConfigureAwait(false);

    private async Task<List<PersonalToken>> TokensAsync(string select, CancellationToken cancellationToken, params (string Name, object Value)[] parameters)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return [.. (await StateCommands.TextsAsync(connection, null, select, cancellationToken, parameters).ConfigureAwait(false)).Select(TokenOf)];
    }

    /// <summary>The token of a row, revoked when the row says so: the identifier names the row when one of its lines does not read.</summary>
    private static PersonalToken TokenOf(string row)
    {
        var parts = row.Split('\n', 3);
        var place = $"the row {parts[0]} of personal_tokens";
        var token = PersonalTokenLines.TokenOf(parts[1], place);
        if (parts.Length < 3)
        {
            return token;
        }

        var (id, revocation) = TokenRevocationLines.RevocationOf(parts[2], place);
        return id == token.Key.Id ? token.Revoked(revocation) : throw new InvalidDataException(place);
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
