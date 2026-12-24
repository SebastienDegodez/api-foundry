using System.Text.Json;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IClientLocksGateway"/>: the <c>kiota-lock.json</c> Kiota wrote in the folder of the client, in the
/// repository at <paramref name="repository"/> (FR-405, EP-004-S04 Q4). It reads <c>descriptionLocation</c>,
/// <c>kiotaVersion</c>, <c>language</c>, <c>includePatterns</c> and <c>excludePatterns</c>, as Kiota writes them, and never writes the file.
/// A lock that is not such a JSON object, or whose patterns are not patterns of paths (blank, or read as an option of Kiota
/// or a response file: <c>-</c>, <c>@</c>), is refused with <see cref="ClientLockUnreadableException"/>.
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
                new LockedOrigin(new ContractPlace(root.GetProperty("descriptionLocation").GetString() ?? string.Empty), Generator(root)),
                new LockedCode(Language(root, client), new GenerationFilters(Patterns(root, "includePatterns"), Patterns(root, "excludePatterns"))));
        }
        catch (Exception unreadable) when (unreadable is JsonException or KeyNotFoundException or InvalidOperationException or ArgumentException)
        {
            throw new ClientLockUnreadableException(client.LockFile);
        }
    }

    /// <summary>The version of Kiota that wrote the lock; none when the lock does not say.</summary>
    private static GeneratorVersion? Generator(JsonElement root) =>
        root.TryGetProperty("kiotaVersion", out var version) && !string.IsNullOrWhiteSpace(version.GetString()) ? GeneratorVersion.Of(version.GetString()!) : null;

    /// <summary>The language of the client; the one Foundry generates in that folder, when the lock does not say.</summary>
    private static LockedLanguage Language(JsonElement root, ClientName client) =>
        root.TryGetProperty("language", out var language) && language.GetString() is { } written && !string.IsNullOrWhiteSpace(written) ? new(written.Trim()) : LockedLanguage.Of(client.Language);

    /// <summary>The patterns of that array, none when the lock has none; a null one is refused as any pattern that is not one.</summary>
    private static OperationFilters Patterns(JsonElement root, string name) =>
        root.TryGetProperty(name, out var patterns) ? new([.. patterns.EnumerateArray().Select(pattern => new OperationFilter(pattern.GetString()!))]) : OperationFilters.None;
}
