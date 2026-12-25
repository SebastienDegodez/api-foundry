using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The names the folders of the team spaces hold (FR-607), read again at each call: of each folder named as a team space, its name,
/// the services of its <c>services.yaml</c> (<see cref="TeamServicesFile"/>) and the repositories of its <c>config.yaml</c>
/// (<see cref="FileSystemTeamFolder"/>). One file that is there and does not read leaves every name unknown; each such file is told to the operator (<see cref="UnreadSources"/>).
/// </summary>
internal sealed class FileSystemTeamNames(string directory, Action<string>? tell = null) : ITeamNameFilesGateway
{
    private const string ConfigurationFile = "config.yaml";

    private readonly TeamSpaceFolders folders = new(directory);
    private readonly TeamServicesFile services = new(directory);
    private readonly FileSystemTeamFolder settings = new(directory);
    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn);

    public async ValueTask<KnownTeamNames?> ReadAsync(CancellationToken cancellationToken)
    {
        if (await ReadOrTellAsync(directory, () => Task.FromResult(folders.Listed())) is not { } teamSpaces)
        {
            return null;
        }

        var read = new List<KnownTeamNames?>();
        foreach (var teamSpace in teamSpaces)
        {
            read.Add(await OfAsync(teamSpace, cancellationToken));
        }

        return read.Contains(null) ? null : new KnownTeamNames([.. read.SelectMany(names => names!.Names)], [.. read.SelectMany(names => names!.Repositories)]);
    }

    /// <summary>The names of one team space, both its files read even when the first does not, so that each is told.</summary>
    private async Task<KnownTeamNames?> OfAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        var declared = await ReadOrTellAsync(services.PathOf(teamSpace), () => services.ReadAsync(teamSpace, cancellationToken));
        var repositories = await ReadOrTellAsync(Path.Combine(folders.FoundryFolder(teamSpace), ConfigurationFile), () => RepositoriesAsync(teamSpace, cancellationToken));
        return declared is null || repositories is null ? null : new KnownTeamNames([teamSpace.Value, .. declared], repositories);
    }

    private async Task<IReadOnlyList<RepositoryName>> RepositoriesAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        await settings.ConfigurationUnreadableAsync(teamSpace, cancellationToken)
            ? throw new IOException("It is no UTF-8 text file of its team space")
            : (await settings.RepositoriesAsync(teamSpace, cancellationToken)).Names();

    private async Task<T?> ReadOrTellAsync<T>(string file, Func<Task<T>> read)
        where T : class
    {
        try
        {
            var names = await read();
            unread.Forget(file);
            return names;
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            unread.Tell(file, unreadable.Message);
            return null;
        }
    }
}
