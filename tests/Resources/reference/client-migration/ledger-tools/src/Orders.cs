using System.Net.Http.Json;

namespace LedgerTools;

/// <summary>The orders the ledger closes, asked of acme-orders by hand.</summary>
public sealed class Orders(HttpClient http)
{
    public Task<Order?> ReadAsync(string id, CancellationToken cancellation) =>
        http.GetFromJsonAsync<Order>("orders/" + Uri.EscapeDataString(id), cancellation);
}

public sealed record Order(string Id, string Status);
