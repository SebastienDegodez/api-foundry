using System.Globalization;
using System.Text;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads and writes the subscriptions each team space declares in <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/subscriptions.yaml</c>
/// (FR-303, NFR-03), beside its <c>services.yaml</c>: a list <c>subscriptions</c> of <c>api</c>, <c>operation</c> (absent
/// for the whole API) and <c>declaredAt</c> (UTC), in the order they were declared. Read through
/// <see cref="DeclarationFiles"/>, again at each call: a file it does not read declares nothing, an entry without an API or a
/// date is skipped alone. Written to a temporary file then replaced, one change at a time per file in the process, never
/// through a link nor out of the team space's folder; a file present that does not read is never overwritten
/// (<see cref="TeamFolderUnreadableException"/>), and a folder that cannot be written is told as such
/// (<see cref="TeamFolderNotWritableException"/>). Anti-Corruption Layer: no YAML or file-system type leaves it.
/// </summary>
internal sealed class FileSystemTeamSubscriptions(string directory) : ITeamSubscriptionFilesGateway
{
    private const string SubscriptionsFile = "subscriptions.yaml";

    private readonly DeclarationFiles files = new(directory, string.Empty);
    private readonly TeamSpaceFolders teamSpaces = new(directory);

    public async ValueTask ChangeAsync(TeamSpaceId teamSpace, Func<TeamSubscriptions, TeamSubscriptions> change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpace);
        ArgumentNullException.ThrowIfNull(change);
        var gate = StoreFiles.InProcess(Path.Combine(teamSpaces.FoundryFolder(teamSpace), SubscriptionsFile));
        await gate.WaitAsync(cancellationToken);
        try
        {
            var file = Path.Combine(OwnFolder(teamSpace), SubscriptionsFile);
            var current = await files.ReadAsync(teamSpace, SubscriptionsFile, cancellationToken);
            if (current is null && TeamSpaceFolders.Exists(file))
            {
                throw new TeamFolderUnreadableException();
            }

            var changed = change(TeamSubscriptions.Of(Entries(current).Select(Subscription).OfType<TeamSubscription>()));
            await StoreFiles.ReplaceAsync(file, Encoding.UTF8.GetBytes(Yaml(changed)), cancellationToken);
        }
        catch (Exception unwritable) when (unwritable is IOException or UnauthorizedAccessException)
        {
            throw new TeamFolderNotWritableException(unwritable);
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask<IReadOnlyList<DeclaredSubscription>> DeclaredAsync(CancellationToken cancellationToken)
    {
        var declared = new List<DeclaredSubscription>();
        foreach (var teamSpace in TeamSpaces())
        {
            var file = await files.ReadAsync(teamSpace, SubscriptionsFile, cancellationToken);
            declared.AddRange(Entries(file).Select(Subscription).OfType<TeamSubscription>()
                .Select(subscription => new DeclaredSubscription(teamSpace, subscription.Subject.Api.Value, subscription.Subject.Operation, subscription.DeclaredAt)));
        }

        return declared;
    }

    private static IEnumerable<YamlNode> Entries(YamlNode? file) => file.Field("subscriptions").Elements();

    /// <summary>The subscription of an entry; none without a subject or a date.</summary>
    private static TeamSubscription? Subscription(YamlNode entry) =>
        SubscriptionSubject.Named(entry.Field("api").ScalarText(), entry.Field("operation").ScalarText()) is { } subject
        && DateTimeOffset.TryParse(entry.Field("declaredAt").ScalarText(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var at)
            ? new TeamSubscription(subject, at)
            : null;

    /// <summary>The file of these subscriptions, each value between single quotes.</summary>
    private static string Yaml(TeamSubscriptions subscriptions)
    {
        var text = new StringBuilder("subscriptions:");
        text.Append(subscriptions.Any() ? "\n" : " []\n");
        foreach (var subscription in subscriptions)
        {
            text.Append("  - api: ").Append(Quoted(subscription.Subject.Api.Value)).Append('\n');
            text.Append(subscription.Subject.Operation is { } operation ? "    operation: " + Quoted(operation) + "\n" : string.Empty);
            text.Append("    declaredAt: ").Append(Quoted(StoreFiles.InstantText(subscription.DeclaredAt))).Append('\n');
        }

        return text.ToString();
    }

    private static string Quoted(string value) => "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";

    /// <summary>The <c>.foundry</c> folder, created when absent; refused when it is a link or leaves the team space.</summary>
    private string OwnFolder(TeamSpaceId teamSpace)
    {
        var folder = teamSpaces.FoundryFolder(teamSpace);
        Directory.CreateDirectory(folder);
        return new DirectoryInfo(folder).LinkTarget is null && teamSpaces.Within(teamSpace, TeamFiles.RealPath(folder))
            ? folder
            : throw new TeamFolderUnreadableException();
    }

    /// <summary>The team spaces of the directory, by the name of their folder; none when the directory cannot be listed.</summary>
    private IEnumerable<TeamSpaceId> TeamSpaces()
    {
        try
        {
            return [.. new DirectoryInfo(directory).EnumerateDirectories().Select(folder => folder.Name).Where(TeamSpaceId.IsTeamSpace).Order(StringComparer.Ordinal)
                .Select(name => new TeamSpaceId(name))];
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
