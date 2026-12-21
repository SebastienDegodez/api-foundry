using System.Text.Json;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IClientLocksGateway"/>: the <c>kiota-lock.json</c> Kiota wrote in the folder of the client, in the
/// repository at <paramref name="repository"/> (FR-405, EP-004-S04 Q4). It reads <c>descriptionLocation</c>,
/// <c>includePatterns</c> and <c>excludePatterns</c>, as Kiota writes them, and never writes the file. A lock that is not
/// such a JSON object is refused as one that names no contract Foundry served.
/// </summary>
internal sealed class KiotaLockFiles(string repository) : IClientLocksGateway
{
    public async Task<ClientLock?> LockOfAsync(ClientName client, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        var file = Path.Combine(repository, client.LockFile);
        if (!File.Exists(file))
        {
            return null;
        }
        try
        {
            using var read = JsonDocument.Parse(await File.ReadAllTextAsync(file, cancellationToken));
            var root = read.RootElement;
            return new ClientLock(
                root.GetProperty("descriptionLocation").GetString() ?? string.Empty,
                new GenerationFilters(Patterns(root, "includePatterns"), Patterns(root, "excludePatterns")));
        }
        catch (Exception unreadable) when (unreadable is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new ClientLockNotFromFoundryException(client.LockFile);
        }
    }

    /// <summary>The patterns of that array, none when the lock has none.</summary>
    private static IReadOnlyList<string> Patterns(JsonElement root, string name) =>
        root.TryGetProperty(name, out var patterns) ? [.. patterns.EnumerateArray().Select(pattern => pattern.GetString()!)] : [];
}
