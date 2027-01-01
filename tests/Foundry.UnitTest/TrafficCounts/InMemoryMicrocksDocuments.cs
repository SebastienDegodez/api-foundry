using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>The documents of the last reading of Microcks, on a volume that outlives the replicas.</summary>
internal sealed class InMemoryMicrocksDocuments : IMicrocksDocuments
{
    private readonly Dictionary<string, string> documents = [];

    public IReadOnlyList<string> Ids => [.. documents.Keys];

    /// <summary>How many documents were written.</summary>
    public int Writes { get; private set; }

    public Task<string?> ReadAsync(string id, CancellationToken cancellationToken) => Task.FromResult(documents.GetValueOrDefault(id));

    public Task WriteAsync(string id, string document, CancellationToken cancellationToken)
    {
        Writes++;
        documents[id] = document;
        return Task.CompletedTask;
    }

    public Task KeepOnlyAsync(IReadOnlySet<string> ids, CancellationToken cancellationToken)
    {
        documents.Keys.Except(ids).ToList().ForEach(gone => documents.Remove(gone));
        return Task.CompletedTask;
    }
}
