using System.Collections.Concurrent;
using System.Text;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The first launch of each team space in its own <c>.foundry/</c> folder under one directory (E5.6, PRD §10): the key
/// <c>setup</c> of <c>config.yaml</c> holds its choices (<c>contracts</c>, <c>delivery</c>, <c>microcks</c>,
/// <c>traffic: skipped</c>, <c>ai: none</c>). Recording them also allows the repository of the contracts under
/// <c>repositories</c>, replacing the one a previous first launch allowed, and writes a seed, the team space's name, when
/// there is none, so that the space generates at once (E1.7). Every other key is kept (its comments are not). Microcks
/// skipped, a <c>mappings.yaml</c> with an empty <c>traffic</c> section is created when the folder has none: without
/// Microcks, flows reach their contract by <c>service.name</c> or by that file (§14).
/// </summary>
/// <remarks>
/// Isolation (§11): a <c>config.yaml</c> or <c>.foundry</c> folder that is a link, or whose real path leaves
/// <c>&lt;directory&gt;/&lt;team space&gt;/</c>, is never read nor written through: the space reads as configured in its
/// repository. Each write goes to a temporary file of the same folder, moved over the old one, one team space at a time
/// in this process; an empty or unreadable <c>config.yaml</c> (a torn write, a hand edit) reads as configured in the
/// repository and is never overwritten. Anti-Corruption Layer: no YAML or file-system type leaves it.
/// </remarks>
public sealed class FileSystemTeamSetups : ITeamSetupsGateway
{
    private const string ConfigurationFile = "config.yaml";
    private const string MappingsFile = "mappings.yaml";
    private const string SetupKey = "setup";
    private const string Skipped = "skipped";
    private const string RepositoriesKey = "repositories";

    private const string Mappings = """
        # Flow -> contract mapping without Microcks (PRD §14): a flow reaches its contract by its
        # service.name, else by the label foundry-service-name of its API in Microcks, else by an
        # entry of this section, such as
        #   - service: order-service
        #     api: Order API
        #     version: "1.3"
        traffic: []

        """;

    private readonly ConcurrentDictionary<string, Lock> locks = new(StringComparer.Ordinal);
    private readonly TeamSpaceFolders teamSpaces;

    public FileSystemTeamSetups(string directory)
    {
        teamSpaces = new TeamSpaceFolders(directory);
    }

    public SetupState State(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        if (!TeamSpaceFolders.Exists(ConfigurationOf(teamSpaceId)))
        {
            return SetupState.FirstLaunch;
        }

        return StateOf(Configuration(teamSpaceId));
    }

    /// <summary>The async twin of <see cref="State"/>: the same state, the configuration read without blocking.</summary>
    public async ValueTask<SetupState> StateAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        if (!TeamSpaceFolders.Exists(ConfigurationOf(teamSpaceId)))
        {
            return SetupState.FirstLaunch;
        }

        return StateOf(await ConfigurationAsync(teamSpaceId, cancellationToken));
    }

    private static SetupState StateOf(YamlMappingNode? configuration) =>
        configuration?.Field(SetupKey) is not null ? SetupState.SetUp : SetupState.ConfiguredInRepository;

    public TeamSetup? Setup(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return Chosen(Configuration(teamSpaceId)?.Field(SetupKey));
    }

    /// <summary>The async twin of <see cref="Setup"/>: the same choices, the configuration read without blocking.</summary>
    public async ValueTask<TeamSetup?> SetupAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return Chosen((await ConfigurationAsync(teamSpaceId, cancellationToken))?.Field(SetupKey));
    }

    public void Record(TeamSpaceId teamSpaceId, TeamSetup setup)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(setup);
        lock (locks.GetOrAdd(teamSpaceId.Value, _ => new Lock()))
        {
            State(teamSpaceId).RequireSetupAllowed();
            var configuration = WithSetup(teamSpaceId, Configuration(teamSpaceId) ?? new YamlMappingNode(), setup);
            var folder = OwnFolder(teamSpaceId);
            // The configuration is written beside the old one and moved over it: a crash never leaves an empty config.yaml
            // (which would read as configured in the repository).
            StoreFiles.Replace(Path.Combine(folder, ConfigurationFile), Encoding.UTF8.GetBytes(Yaml(configuration)));
            if (setup.WithoutMicrocks())
            {
                CreateMappings(Path.Combine(folder, MappingsFile));
            }
        }
    }

    /// <summary>
    /// The async twin of <see cref="Record"/>: the same write, under the in-process gate of the configuration file, the
    /// configuration read and replaced without blocking.
    /// </summary>
    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, TeamSetup setup, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(setup);
        var gate = StoreFiles.InProcess(ConfigurationOf(teamSpaceId));
        await gate.WaitAsync(cancellationToken);
        try
        {
            (await StateAsync(teamSpaceId, cancellationToken)).RequireSetupAllowed();
            var configuration = WithSetup(teamSpaceId, await ConfigurationAsync(teamSpaceId, cancellationToken) ?? new YamlMappingNode(), setup);
            var folder = OwnFolder(teamSpaceId);
            await StoreFiles.ReplaceAsync(Path.Combine(folder, ConfigurationFile), Encoding.UTF8.GetBytes(Yaml(configuration)), cancellationToken);
            if (setup.WithoutMicrocks())
            {
                await CreateMappingsAsync(Path.Combine(folder, MappingsFile), cancellationToken);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The configuration with the setup written into it: its seed, the repository allowed and the choices (other keys kept).</summary>
    private static YamlMappingNode WithSetup(TeamSpaceId teamSpaceId, YamlMappingNode configuration, TeamSetup setup)
    {
        if (configuration.Field("seed").ScalarText() is not { } seed || string.IsNullOrWhiteSpace(seed))
        {
            configuration.Children[Key("seed")] = Text(teamSpaceId.Value);
        }

        if (Chosen(configuration.Field(SetupKey)) is { } previous)
        {
            Forget(configuration, previous.Contracts.Repository);
        }

        Allow(configuration, setup.Contracts.Repository);
        configuration.Children[Key(SetupKey)] = Written(setup);
        return configuration;
    }

    private string ConfigurationOf(TeamSpaceId teamSpaceId) => Path.Combine(teamSpaces.FoundryFolder(teamSpaceId), ConfigurationFile);

    /// <summary>
    /// The configuration as a mapping; none when absent, a link (or in a linked <c>.foundry</c> folder), out of the team
    /// space, empty or unreadable.
    /// </summary>
    private YamlMappingNode? Configuration(TeamSpaceId teamSpaceId)
    {
        var file = ConfigurationOf(teamSpaceId);
        if (Linked(teamSpaceId, file) || teamSpaces.OwnFile(teamSpaceId, file) is not { } own)
        {
            return null;
        }

        try
        {
            return TeamYaml.ReadFirstDocument(own) as YamlMappingNode;
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>The async twin of <see cref="Configuration"/>: the same mapping, the file read without blocking.</summary>
    private async Task<YamlMappingNode?> ConfigurationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var file = ConfigurationOf(teamSpaceId);
        if (Linked(teamSpaceId, file) || teamSpaces.OwnFile(teamSpaceId, file) is not { } own)
        {
            return null;
        }

        try
        {
            return await TeamYaml.ReadFirstDocumentAsync(own, cancellationToken) as YamlMappingNode;
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>Whether the file or the <c>.foundry</c> folder is itself a link: a first launch never writes through one.</summary>
    private bool Linked(TeamSpaceId teamSpaceId, string file) =>
        new FileInfo(file).LinkTarget is not null || new DirectoryInfo(teamSpaces.FoundryFolder(teamSpaceId)).LinkTarget is not null;

    /// <summary>The choices of a previous first launch; none when absent or edited into something unreadable.</summary>
    private static TeamSetup? Chosen(YamlNode? setup)
    {
        if (setup is not YamlMappingNode chosen)
        {
            return null;
        }

        try
        {
            var contracts = chosen.Field("contracts");
            var microcks = chosen.Field("microcks") as YamlMappingNode;
            return new TeamSetup(
                new ContractSource(
                    new RepositoryName(Forge.Named(TextOf(contracts.Field("forge"))), TextOf(contracts.Field("repository"))),
                    new ContractFilePattern(TextOf(contracts.Field("files")))),
                new DeliveryPlan(
                    DeliveryChannel.Named(TextOf(chosen.Field("delivery"))),
                    microcks is null ? null : MicrocksLink.Of(TextOf(microcks.Field("url")), TextOf(microcks.Field("serviceAccount")))));
        }
        catch (Exception unreadable) when (unreadable is not (OutOfMemoryException or StackOverflowException))
        {
            // Every refusal of the domain (forge, repository, pattern, channel, address) means the same: no choice to show.
            return null;
        }
    }

    private static string TextOf(YamlNode? node) => node.ScalarText() ?? string.Empty;

    private static YamlMappingNode Written(TeamSetup setup) => new()
    {
        { Key("contracts"), new YamlMappingNode
            {
                { Key("forge"), Text(setup.Contracts.Repository.Forge.Identifier) },
                { Key("repository"), Text(setup.Contracts.Repository.Value) },
                { Key("files"), Text(setup.Contracts.Files.Value) },
            }
        },
        { Key("delivery"), Text(setup.Delivery.Channel.Identifier) },
        { Key("microcks"), setup.Delivery.Microcks is { } link
            ? new YamlMappingNode { { Key("url"), Text(link.Address.OriginalString) }, { Key("serviceAccount"), Text(link.Account.Name) } }
            : Text(Skipped)
        },
        { Key("traffic"), Text(Skipped) },
        { Key("ai"), Text("none") },
    };

    /// <summary>The repository joins the list of its forge under <c>repositories</c>, once.</summary>
    private static void Allow(YamlMappingNode configuration, RepositoryName repository)
    {
        if (configuration.Field(RepositoriesKey) is not YamlMappingNode repositories)
        {
            repositories = [];
            configuration.Children[Key(RepositoriesKey)] = repositories;
        }

        if (repositories.Field(repository.Forge.Identifier) is not YamlSequenceNode allowed)
        {
            allowed = [];
            repositories.Children[Key(repository.Forge.Identifier)] = allowed;
        }

        if (!allowed.Children.Any(name => name.ScalarText() == repository.Value))
        {
            allowed.Add(Text(repository.Value));
        }
    }

    /// <summary>The repository a previous first launch allowed leaves the list: a re-run replaces it.</summary>
    private static void Forget(YamlMappingNode configuration, RepositoryName repository)
    {
        if (configuration.Field(RepositoriesKey).Field(repository.Forge.Identifier) is YamlSequenceNode allowed)
        {
            foreach (var name in allowed.Children.Where(name => name.ScalarText() == repository.Value).ToList())
            {
                allowed.Children.Remove(name);
            }
        }
    }

    /// <summary>The <c>.foundry</c> folder, created when absent; refused when it is a link or leaves the team space.</summary>
    private string OwnFolder(TeamSpaceId teamSpaceId)
    {
        var folder = teamSpaces.FoundryFolder(teamSpaceId);
        Directory.CreateDirectory(folder);
        if (new DirectoryInfo(folder).LinkTarget is not null || !teamSpaces.Within(teamSpaceId, TeamFiles.RealPath(folder)))
        {
            throw new TeamSpaceConfiguredInRepositoryException();
        }

        return folder;
    }

    /// <summary>Creates <c>mappings.yaml</c> unless something, a link included, is already there.</summary>
    private static void CreateMappings(string file)
    {
        if (TeamSpaceFolders.Exists(file))
        {
            return;
        }

        try
        {
            using var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.Write(Encoding.UTF8.GetBytes(Mappings));
        }
        catch (IOException) when (TeamSpaceFolders.Exists(file))
        {
            // Created meanwhile, by hand or by another replica: it is kept.
        }
    }

    /// <summary>The async twin of <see cref="CreateMappings"/>: the same file, written without blocking.</summary>
    private static async Task CreateMappingsAsync(string file, CancellationToken cancellationToken)
    {
        if (TeamSpaceFolders.Exists(file))
        {
            return;
        }

        try
        {
            await using var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 4096, useAsync: true);
            await stream.WriteAsync(Encoding.UTF8.GetBytes(Mappings), cancellationToken);
        }
        catch (IOException) when (TeamSpaceFolders.Exists(file))
        {
            // Created meanwhile, by hand or by another replica: it is kept.
        }
    }

    private static string Yaml(YamlMappingNode configuration)
    {
        using var writer = new StringWriter();
        new YamlStream(new YamlDocument(configuration)).Save(new Emitter(writer, EmitterSettings.Default.WithBestWidth(int.MaxValue)), false);
        return writer.ToString();
    }

    private static YamlScalarNode Key(string name) => new(name);

    /// <summary>A text, double-quoted when a YAML reader would read it plain as another type (<c>true</c>, <c>4211</c>, <c>null</c>).</summary>
    private static YamlScalarNode Text(string value)
    {
        var plain = new YamlScalarNode(value) { Style = ScalarStyle.Plain };
        return plain.IsText() ? new YamlScalarNode(value) : new YamlScalarNode(value) { Style = ScalarStyle.DoubleQuoted };
    }
}
