using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The evolutions of contracts in the database of the instance's state, SQLite or PostgreSQL (FR-204): one row of <c>contract_evolutions</c>
/// each, holding the very JSON document the file mode writes (<see cref="FileContractEvolutions"/>).
/// </summary>
internal sealed class DatabaseContractEvolutions(IStateDatabase database, Action<string>? skipped = null) : IContractEvolutionRepository
{
    private const string Insert = "INSERT INTO contract_evolutions (api, id, team_space, document) VALUES (@api, @id, @team, @document) ON CONFLICT (api, id) DO NOTHING";

    private const string Select = "SELECT document FROM contract_evolutions WHERE api = @api";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task AddAsync(ContractEvolution evolution, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(evolution);
        var ((author, _), (api, _)) = evolution.File();
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken, ("@api", api.Name.Value), ("@id", evolution.Id.Value),
            ("@team", author.Space.Value), ("@document", StoredContractEvolution.TextOf(evolution))).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ContractEvolution>> AboutAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(apis);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var evolutions = new List<ContractEvolution>();
        foreach (var api in apis)
        {
            var documents = await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@api", api.Value)).ConfigureAwait(false);
            evolutions.AddRange(documents.Select(document => StoredContractEvolution.Read(document, skipped)).OfType<ContractEvolution>());
        }

        return evolutions;
    }

    public Task<IReadOnlyList<ContractEvolution>> ProposedByAsync(TeamSpaceId space, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task SaveAsync(ContractEvolution evolution, CancellationToken cancellationToken) => throw new NotSupportedException();
}
