using System.Text;
using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using Foundry.Domain.Traffic;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads each team space's <c>.foundry/</c> folder under one directory: <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/</c>
/// (PRD §10). Anti-Corruption Layer: no YAML or file-system type leaves it. A missing folder or file reads as the standard
/// settings. A <c>config.yaml</c> that is not a regular file, or whose real path leaves its team space's folder (a symbolic
/// link to another team's file, §11 Isolation), reads as absent. A <c>config.yaml</c> that is not YAML, or not UTF-8 text, is
/// refused with <see cref="IOException"/>.
/// </summary>
/// <remarks>
/// The team folder on disk, for the team context (<see cref="ITeamFolderGateway"/>, <see cref="ITeamFolderFilesGateway"/>),
/// the traffic settings (<see cref="ITeamTrafficSettingsGateway"/>, EP-012) and the divergence settings
/// (<see cref="ITeamDivergenceSettingsGateway"/>, EP-014). Dictionaries and memory files are read from disk on every call
/// (a file changed in the repository is read again, story
/// #55): <c>.foundry/dictionaries/</c> holds the <c>.csv</c>, <c>.yaml</c> and <c>.yml</c> files but <c>links.yaml</c> and
/// <c>transitions.yaml</c>, <c>.foundry/memory/</c> the <c>.yaml</c> and <c>.yml</c> ones, each listed in ordinal file-name
/// order. A dictionary or a memory file that is not UTF-8 text, is larger than <see cref="MaxTextBytes"/>, or whose real
/// path leaves its team space's folder is refused with <see cref="DictionaryNotReadableException"/> or
/// <see cref="MemoryFileNotReadableException"/>. It also tells the primary source of the contracts
/// (<see cref="ITeamContractSourcesGateway"/>), the repositories it allows (<see cref="ITeamRepositoriesGateway"/>), how
/// the team follows its divergences up (<see cref="ITeamDivergenceSettingsGateway"/>) and the AI provider it chose
/// (<see cref="ITeamAiChoicesGateway"/>, key <c>ai</c>, E4.5), on the same helpers (<see cref="OwnConfiguration"/>,
/// <see cref="TeamYaml"/>).
/// </remarks>
public sealed class FileSystemTeamFolder : ITeamFolderGateway, ITeamFolderFilesGateway, ITeamTrafficSettingsGateway, ITeamContractSourcesGateway, ITeamRepositoriesGateway, ITeamDivergenceSettingsGateway, ITeamAiChoicesGateway
{
    private const string ConfigurationFile = "config.yaml";
    private const string DictionariesFolder = "dictionaries";
    private const string MemoryFolder = "memory";

    /// <summary>The largest text read whole (a configuration, a dictionary, a memory file): four bytes for each character <see cref="TeamYaml"/> reads.</summary>
    internal const int MaxTextBytes = 4 * TeamYaml.MostCharacters;

    private static string[] DictionaryExtensions => ["csv", "yaml", "yml"];
    private static string[] MemoryExtensions => ["yaml", "yml"];

    /// <summary>The links (E3.4) and the transitions (E3.5) the team declares: not value dictionaries.</summary>
    private static readonly string[] ReservedFiles = ["links.yaml", "transitions.yaml"];

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private readonly TeamSpaceFolders teamSpaces;

    public FileSystemTeamFolder(string directory)
    {
        teamSpaces = new TeamSpaceFolders(directory);
    }

    /// <summary>
    /// What its <c>config.yaml</c> sets for the generations (E1.7, E1.16, PRD §11 Languages): <c>seed</c>,
    /// <c>prLanguage</c> and <c>examples</c>. A missing folder or file reads as no seed, the default language and complete
    /// examples; a file that is not YAML or not UTF-8 text is refused with <see cref="IOException"/>.
    /// </summary>
    public TeamConfiguration Configuration(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return new TeamConfiguration((Seed?)null, PullRequestLanguage.Configured(null));
        }

        return ConfigurationOf(TeamYaml.ReadFirstDocument(own));
    }

    /// <summary>The async twin of <see cref="Configuration"/>: the same configuration, the file read without blocking.</summary>
    public async ValueTask<TeamConfiguration> ConfigurationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return new TeamConfiguration((Seed?)null, PullRequestLanguage.Configured(null));
        }

        return ConfigurationOf(await TeamYaml.ReadFirstDocumentAsync(own, cancellationToken));
    }

    private static TeamConfiguration ConfigurationOf(YamlNode? configuration) => new(
        Text(configuration, "seed") is { } seed ? new Seed(seed) : null,
        PullRequestLanguage.Configured(Text(configuration, "prLanguage")),
        ExamplesMode.Configured(Text(configuration, "examples")));

    /// <summary>
    /// The algorithms its <c>config.yaml</c> switches off (E1.12): the list under <c>disabledAlgorithms</c>, in flow style
    /// (<c>[a, b]</c>) or block style; nothing for a file that is absent, linked out of the team space, not YAML or not
    /// UTF-8 text, for a value that is not a list, and for an item that is not text.
    /// </summary>
    public DisabledAlgorithms DisabledAlgorithms(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return Foundry.Domain.SharedKernel.DisabledAlgorithms.None();
        }

        try
        {
            return DisabledAlgorithmsOf(TeamYaml.ReadFirstDocument(own));
        }
        catch (IOException)
        {
            return Foundry.Domain.SharedKernel.DisabledAlgorithms.None();
        }
    }

    /// <summary>The async twin of <see cref="DisabledAlgorithms"/>: the same algorithms, the file read without blocking.</summary>
    public async ValueTask<Foundry.Domain.SharedKernel.DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return Foundry.Domain.SharedKernel.DisabledAlgorithms.None();
        }

        try
        {
            return DisabledAlgorithmsOf(await TeamYaml.ReadFirstDocumentAsync(own, cancellationToken));
        }
        catch (IOException)
        {
            return Foundry.Domain.SharedKernel.DisabledAlgorithms.None();
        }
    }

    private static Foundry.Domain.SharedKernel.DisabledAlgorithms DisabledAlgorithmsOf(YamlNode? document)
    {
        var names = document.Field("disabledAlgorithms");
        return names is YamlSequenceNode
            ? Foundry.Domain.SharedKernel.DisabledAlgorithms.Of(Texts(names))
            : Foundry.Domain.SharedKernel.DisabledAlgorithms.None();
    }

    /// <summary>
    /// The AI provider its <c>config.yaml</c> names under <c>ai</c> (E4.5): none when the file is absent, linked out of the
    /// team space, not YAML or not UTF-8 text, when the key is missing, <c>none</c>, or a value that is not a provider name:
    /// the team space then allows no AI.
    /// </summary>
    public AiProvider? AiProviderOf(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return null;
        }

        try
        {
            return AiProvider.Named(Text(TeamYaml.ReadFirstDocument(own), "ai"));
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>The async twin of <see cref="AiProviderOf"/>: the same provider, the configuration read without blocking.</summary>
    public async ValueTask<AiProvider?> AiProviderOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return null;
        }

        try
        {
            return AiProvider.Named(Text(await TeamYaml.ReadFirstDocumentAsync(own, cancellationToken), "ai"));
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>The async twin of <see cref="Dictionaries"/>: the same names, the folder listed as the synchronous member lists it.</summary>
    public ValueTask<DictionaryNames> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Dictionaries(teamSpaceId));

    /// <summary>The names of its dictionaries, in file-name order; none without a <c>dictionaries</c> folder.</summary>
    public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return new DictionaryNames(Names(Path.Combine(FoundryFolder(teamSpaceId), DictionariesFolder), IsDictionary));
    }

    /// <summary>Its dictionaries, read from disk on every call, in file-name order.</summary>
    public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var folder = Path.Combine(FoundryFolder(teamSpaceId), DictionariesFolder);
        return [.. Names(folder, IsDictionary).Select(name => ReadDictionary(name, ReadText(teamSpaceId, name, Path.Combine(folder, name.Value))))];
    }

    /// <summary>The async twin of <see cref="ReadDictionaries"/>: the same dictionaries, each file read without blocking.</summary>
    public async ValueTask<IReadOnlyList<TeamDictionary>> ReadDictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var folder = Path.Combine(FoundryFolder(teamSpaceId), DictionariesFolder);
        var dictionaries = new List<TeamDictionary>();
        foreach (var name in Names(folder, IsDictionary))
        {
            dictionaries.Add(ReadDictionary(name, await ReadTextAsync(teamSpaceId, name, Path.Combine(folder, name.Value), cancellationToken)));
        }

        return dictionaries;
    }

    /// <summary>
    /// The <c>.yaml</c> and <c>.yml</c> files of <c>.foundry/memory/</c>, in file-name order, read as YAML dictionaries
    /// (E4.2); one that cannot be, is not UTF-8 text or whose real path leaves the team space's folder is refused with
    /// <see cref="MemoryFileNotReadableException"/>.
    /// </summary>
    public IReadOnlyList<TeamDictionary> ReadMemory(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var folder = Path.Combine(FoundryFolder(teamSpaceId), MemoryFolder);
        return [.. Names(folder, IsMemory).Select(name => Memory(name, ReadMemoryText(teamSpaceId, name, Path.Combine(folder, name.Value))))];
    }

    /// <summary>The async twin of <see cref="ReadMemory"/>: the same memory files, each read without blocking.</summary>
    public async ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var folder = Path.Combine(FoundryFolder(teamSpaceId), MemoryFolder);
        var memory = new List<TeamDictionary>();
        foreach (var name in Names(folder, IsMemory))
        {
            memory.Add(Memory(name, await ReadMemoryTextAsync(teamSpaceId, name, Path.Combine(folder, name.Value), cancellationToken)));
        }

        return memory;
    }

    /// <summary>The UTF-8 text of one of the team space's dictionaries; none for any other name, a path or a dictionary of another team space included (§11 Isolation).</summary>
    public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(dictionary);
        var folder = Path.Combine(FoundryFolder(teamSpaceId), DictionariesFolder);
        return Names(folder, IsDictionary).Contains(dictionary) ? ReadText(teamSpaceId, dictionary, Path.Combine(folder, dictionary.Value)) : null;
    }

    /// <summary>The async twin of <see cref="DictionaryText"/>: the same text, read without blocking.</summary>
    public async ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(dictionary);
        var folder = Path.Combine(FoundryFolder(teamSpaceId), DictionariesFolder);
        return Names(folder, IsDictionary).Contains(dictionary)
            ? await ReadTextAsync(teamSpaceId, dictionary, Path.Combine(folder, dictionary.Value), cancellationToken)
            : null;
    }

    /// <summary>The UTF-8 text of one of the team space's memory files; none for any other name (§11 Isolation).</summary>
    public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(file);
        var folder = Path.Combine(FoundryFolder(teamSpaceId), MemoryFolder);
        return Names(folder, IsMemory).Contains(file) ? ReadMemoryText(teamSpaceId, file, Path.Combine(folder, file.Value)) : null;
    }

    /// <summary>The async twin of <see cref="MemoryText"/>: the same text, read without blocking.</summary>
    public async ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(file);
        var folder = Path.Combine(FoundryFolder(teamSpaceId), MemoryFolder);
        return Names(folder, IsMemory).Contains(file)
            ? await ReadMemoryTextAsync(teamSpaceId, file, Path.Combine(folder, file.Value), cancellationToken)
            : null;
    }

    /// <summary>
    /// The UTF-8 text of <c>config.yaml</c>; none when there is none, when it is not UTF-8 text or too large, or when its
    /// real path leaves the team space's folder: another team's configuration is never read nor proposed (§11 Isolation).
    /// </summary>
    public string? ConfigurationTextOf(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        return OwnConfiguration(teamSpaceId, file) is { } own ? Utf8Text(own) : EmptyConfiguration(teamSpaceId, file) ? string.Empty : null;
    }

    /// <summary>The async twin of <see cref="ConfigurationTextOf"/>: the same text, read without blocking.</summary>
    public async ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        return OwnConfiguration(teamSpaceId, file) is { } own
            ? await Utf8TextAsync(own, cancellationToken)
            : EmptyConfiguration(teamSpaceId, file) ? string.Empty : null;
    }

    /// <summary>
    /// Whether a <c>config.yaml</c> exists that <see cref="ConfigurationTextOf"/> does not read: linked out of the team
    /// space's folder, not a regular file, not UTF-8 text or too large (E4.3, E5.3).
    /// </summary>
    public bool ConfigurationUnreadable(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        return ConfigurationPresent(file) && ConfigurationTextOf(teamSpaceId) is null;
    }

    /// <summary>The async twin of <see cref="ConfigurationUnreadable"/>: the same answer, the text read without blocking.</summary>
    public async ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        return ConfigurationPresent(file) && await ConfigurationTextOfAsync(teamSpaceId, cancellationToken) is null;
    }

    /// <summary>Whether a <c>config.yaml</c> exists at this path: a file, a link (whatever it points to) or a folder.</summary>
    private static bool ConfigurationPresent(string file)
    {
        var info = new FileInfo(file);
        return info.LinkTarget is not null || info.Exists || Directory.Exists(file);
    }

    /// <summary>This dictionary text read with the rules of <see cref="ReadDictionaries"/>.</summary>
    public TeamDictionary ReadDictionary(DictionaryName dictionary, string text)
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(text);
        return dictionary.Value.EndsWith(".csv", StringComparison.Ordinal)
            ? DictionaryFiles.Csv(dictionary, text)
            : DictionaryFiles.Yaml(dictionary, text);
    }

    /// <summary>The async twin of <see cref="ReadDictionary"/>: the same dictionary, a pure reading that needs no I/O.</summary>
    public ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadDictionary(dictionary, text));

    /// <summary>
    /// The settings of the Settings screen read from this <c>config.yaml</c> text as <see cref="Configuration"/> and
    /// <see cref="SettingsOf"/> read them (PRD §19, §10): <c>prLanguage</c> as a scalar, <c>traffic.retentionDays</c> as
    /// written and, when it is a whole number, as that number of days, before the bound of 1 to 30 days is applied; whether
    /// the text is one YAML document. A text that is not YAML gives <see cref="ConfiguredSettings.Unread"/>.
    /// </summary>
    public ConfiguredSettings ReadConfiguration(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        try
        {
            var documents = CountDocuments(text);
            var configuration = TeamYaml.ReadFirstDocument(new StringReader(text));
            var days = configuration.Field("traffic").Field("retentionDays");
            return new ConfiguredSettings(
                documents <= 1,
                Text(configuration, "prLanguage"),
                days.ScalarText(),
                days.Integer() is { } whole && whole >= 1 ? whole : null);
        }
        catch (Exception notYaml) when (notYaml is IOException or YamlException or InvalidOperationException or ArgumentException)
        {
            return ConfiguredSettings.Unread();
        }
    }

    /// <summary>The async twin of <see cref="ReadConfiguration"/>: the same settings, a pure reading that needs no I/O.</summary>
    public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadConfiguration(text));

    private static int CountDocuments(string text)
    {
        var parser = new Parser(new StringReader(text));
        var documents = 0;
        while (parser.MoveNext())
        {
            documents += parser.Current is DocumentStart ? 1 : 0;
        }

        return documents;
    }

    /// <summary>The scalar its key holds, as text; none for a missing key, a collection, a null or a blank text.</summary>
    private static string? Text(YamlNode? configuration, string key) =>
        configuration.Field(key).ScalarText() is { } text && !string.IsNullOrWhiteSpace(text) ? text : null;

    /// <summary>The file names of a folder that this filter keeps, regular files only (links followed), in ordinal order.</summary>
    private static List<DictionaryName> Names(string folder, Func<string, bool> filter) =>
        !Directory.Exists(folder)
            ? []
            : [.. Directory.EnumerateFileSystemEntries(folder)
                .Where(file => TeamFiles.RegularFile(file) is not null)
                .Select(Path.GetFileName)
                .OfType<string>()
                .Where(filter)
                .Order(StringComparer.Ordinal)
                .Select(name => new DictionaryName(name))];

    /// <summary>A value dictionary: a <c>.csv</c>, <c>.yaml</c> or <c>.yml</c> file, but not the reserved <c>links.yaml</c> and <c>transitions.yaml</c>.</summary>
    private static bool IsDictionary(string fileName) =>
        Extension(fileName) is { } extension && DictionaryExtensions.Contains(extension) && !ReservedFiles.Contains(fileName);

    private static bool IsMemory(string fileName) => Extension(fileName) is { } extension && MemoryExtensions.Contains(extension);

    private static string? Extension(string fileName)
    {
        var dot = fileName.LastIndexOf('.');
        return dot > 0 ? fileName[(dot + 1)..] : null;
    }

    private static TeamDictionary Memory(DictionaryName name, string content)
    {
        try
        {
            return DictionaryFiles.Yaml(name, content);
        }
        catch (DictionaryNotReadableException)
        {
            throw new MemoryFileNotReadableException(name);
        }
    }

    private string ReadMemoryText(TeamSpaceId teamSpaceId, DictionaryName name, string file)
    {
        try
        {
            return ReadText(teamSpaceId, name, file);
        }
        catch (DictionaryNotReadableException)
        {
            throw new MemoryFileNotReadableException(name);
        }
    }

    /// <summary>The UTF-8 text of a dictionary whose real path stays in its team space; refused otherwise.</summary>
    private string ReadText(TeamSpaceId teamSpaceId, DictionaryName name, string file) =>
        teamSpaces.OwnFile(teamSpaceId, file) is { } real
            ? Utf8Text(real) ?? throw new DictionaryNotReadableException(name)
            : throw new DictionaryNotReadableException(name);

    /// <summary>The async twin of <see cref="ReadText"/>: the same text, read without blocking.</summary>
    private async Task<string> ReadTextAsync(TeamSpaceId teamSpaceId, DictionaryName name, string file, CancellationToken cancellationToken)
    {
        if (teamSpaces.OwnFile(teamSpaceId, file) is not { } real)
        {
            throw new DictionaryNotReadableException(name);
        }

        return await Utf8TextAsync(real, cancellationToken) ?? throw new DictionaryNotReadableException(name);
    }

    /// <summary>The async twin of <see cref="ReadMemoryText"/>: the same text, read without blocking.</summary>
    private async Task<string> ReadMemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName name, string file, CancellationToken cancellationToken)
    {
        try
        {
            return await ReadTextAsync(teamSpaceId, name, file, cancellationToken);
        }
        catch (DictionaryNotReadableException)
        {
            throw new MemoryFileNotReadableException(name);
        }
    }

    /// <summary>The text of a file, UTF-8 only (a byte order mark is kept), at most <see cref="MaxTextBytes"/>; none for any other file.</summary>
    private static string? Utf8Text(string file)
    {
        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize: 0);
            var bytes = new byte[(int)Math.Min(MaxTextBytes + 1L, stream.Length)];
            var read = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
            return read > MaxTextBytes ? null : StrictUtf8.GetString(bytes, 0, read);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
        catch (UnauthorizedAccessException denied)
        {
            throw new IOException(denied.Message, denied);
        }
    }

    /// <summary>The async twin of <see cref="Utf8Text"/>: the same text under the same bound, the bytes read without blocking.</summary>
    private static async Task<string?> Utf8TextAsync(string file, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize: 4096, useAsync: true);
            var bytes = new byte[(int)Math.Min(MaxTextBytes + 1L, stream.Length)];
            var read = await stream.ReadAtLeastAsync(bytes, bytes.Length, throwOnEndOfStream: false, cancellationToken);
            return read > MaxTextBytes ? null : StrictUtf8.GetString(bytes, 0, read);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
        catch (UnauthorizedAccessException denied)
        {
            throw new IOException(denied.Message, denied);
        }
    }

    /// <summary>
    /// What its <c>config.yaml</c> sets for the traffic it receives (E2.2, §11 Données): <c>traffic: {bodyAliases:
    /// {request: [request_body], response: [response_body]}, retentionDays: 7}</c>. A missing key reads as OpenTelemetry's
    /// body attributes alone, kept 7 days; a retention that is not a whole number of days from 1 to 30, the bound of the
    /// Settings screen, reads as 7 days. Its Settings screen shows such a retention as invalid.
    /// </summary>
    public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return TrafficSettings.Standard();
        }

        return TrafficSettingsOf(TeamYaml.ReadFirstDocument(own));
    }

    /// <summary>The async twin of <see cref="SettingsOf"/>: the same settings, the configuration read without blocking.</summary>
    public async ValueTask<TrafficSettings> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return TrafficSettings.Standard();
        }

        return TrafficSettingsOf(await TeamYaml.ReadFirstDocumentAsync(own, cancellationToken));
    }

    private static TrafficSettings TrafficSettingsOf(YamlNode? document)
    {
        var traffic = document.Field("traffic");
        var aliases = traffic.Field("bodyAliases");
        return new TrafficSettings(
            BodyAttributes.WithAliases(Texts(aliases.Field("request")), Texts(aliases.Field("response"))),
            traffic.Field("retentionDays").Integer() is { } days && RetentionPeriod.Allows(days)
                ? RetentionPeriod.OfDays(days)
                : RetentionPeriod.DefaultPeriod());
    }

    /// <summary>
    /// Whether the team space receives traffic (E2.5): <c>traffic: {enabled: false}</c> in its <c>config.yaml</c> switches
    /// its reception off; anything else, or nothing, leaves it on.
    /// </summary>
    public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return ReceptionSwitch.On;
        }

        return ReceptionFrom(TeamYaml.ReadFirstDocument(own));
    }

    /// <summary>The async twin of <see cref="ReceptionOf"/>: the same switch, the configuration read without blocking.</summary>
    public async ValueTask<ReceptionSwitch> ReceptionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return ReceptionSwitch.On;
        }

        return ReceptionFrom(await TeamYaml.ReadFirstDocumentAsync(own, cancellationToken));
    }

    private static ReceptionSwitch ReceptionFrom(YamlNode? document) =>
        document.Field("traffic").Field("enabled").Boolean() == false ? ReceptionSwitch.Off : ReceptionSwitch.On;

    /// <summary>
    /// The repositories its <c>config.yaml</c> allows, by forge (E1.1, E1.5, §11 Isolation):
    /// <c>repositories: {github: [payments/order-api], azure-devops: [contoso/Payments/order-api]}</c>, forge after forge
    /// (GitHub, then Azure DevOps), each in file order. Deny by default: no file, a file linked out of the team space, no
    /// key, a forge Foundry does not know, an item that is not text or not one of its forge's repository names allows
    /// nothing. A file that is not YAML or not UTF-8 text is refused with <see cref="IOException"/>, as
    /// <see cref="Configuration"/>.
    /// </summary>
    public AllowedRepositories Repositories(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return AllowedRepositories.None();
        }

        return RepositoriesOf(TeamYaml.ReadFirstDocument(own));
    }

    /// <summary>The async twin of <see cref="Repositories"/>: the same repositories, the configuration read without blocking.</summary>
    public async ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return AllowedRepositories.None();
        }

        return RepositoriesOf(await TeamYaml.ReadFirstDocumentAsync(own, cancellationToken));
    }

    private static AllowedRepositories RepositoriesOf(YamlNode? document)
    {
        var byForge = document.Field("repositories");
        return new AllowedRepositories(
            new[] { Forge.GitHub, Forge.AzureDevOps }.SelectMany(forge => Texts(byForge.Field(forge.Identifier))
                .Select(name => RepositoryOf(forge, name)).OfType<RepositoryName>()));
    }

    /// <summary>The repository of this name on this forge; none for a text that is not one of its repository names.</summary>
    private static RepositoryName? RepositoryOf(Forge forge, string name)
    {
        try
        {
            return new RepositoryName(forge, name);
        }
        catch (RepositoryLocationInvalidException)
        {
            return null;
        }
    }

    /// <summary>
    /// How the team follows its divergences up (E2.6, E2.10, E2.13): the block <c>divergences</c> of its own
    /// <c>config.yaml</c> (<see cref="DivergenceSettingsBlock"/>); the defaults without one.
    /// </summary>
    public DivergenceHandling HandlingOf(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        return OwnConfiguration(teamSpaceId, file) is { } own
            ? DivergenceSettingsBlock.Read(TeamYaml.ReadFirstDocument(own))
            : DivergenceHandling.Standard();
    }

    /// <summary>The async twin of <see cref="HandlingOf"/>: the same block of its <c>config.yaml</c>, the file read without blocking.</summary>
    public async ValueTask<DivergenceHandling> HandlingOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        return OwnConfiguration(teamSpaceId, file) is { } own
            ? DivergenceSettingsBlock.Read(await TeamYaml.ReadFirstDocumentAsync(own, cancellationToken))
            : DivergenceHandling.Standard();
    }

    /// <summary>
    /// The primary source it designates for the contracts both Microcks and its repository hold (E2.4, PRD §10):
    /// <c>sources: {primary: microcks}</c> in its <c>config.yaml</c>, whatever its case, designates Microcks; anything
    /// else, or nothing, the repository. A file linked out of the team space reads as absent; a file that is not YAML is
    /// refused with <see cref="IOException"/>, as <see cref="Configuration"/>.
    /// </summary>
    public PrimarySource PrimarySource(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return Foundry.Domain.SharedKernel.PrimarySource.Git;
        }

        return PrimarySourceOf(TeamYaml.ReadFirstDocument(own));
    }

    /// <summary>The async twin of <see cref="PrimarySource"/>: the same source, the configuration read without blocking.</summary>
    public async ValueTask<Foundry.Domain.SharedKernel.PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(FoundryFolder(teamSpaceId), ConfigurationFile);
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return Foundry.Domain.SharedKernel.PrimarySource.Git;
        }

        return PrimarySourceOf(await TeamYaml.ReadFirstDocumentAsync(own, cancellationToken));
    }

    private static PrimarySource PrimarySourceOf(YamlNode? document)
    {
        var primary = document.Field("sources").Field("primary");
        return primary.IsText()
            ? Foundry.Domain.SharedKernel.PrimarySource.Designated(((YamlScalarNode)primary!).Value!)
            : Foundry.Domain.SharedKernel.PrimarySource.Git;
    }

    /// <summary>The texts among the items of a list (or the values of a mapping), in their order.</summary>
    private static List<string> Texts(YamlNode? names) =>
        names.Elements().Where(name => name.IsText()).Select(name => ((YamlScalarNode)name).Value!).ToList();

    private string FoundryFolder(TeamSpaceId teamSpaceId) => teamSpaces.FoundryFolder(teamSpaceId);

    /// <summary>
    /// The real path of this <c>config.yaml</c> when it is a regular file that stays in the team space's folder, the
    /// path then read (the file checked is the file read); <see langword="null"/> for one linked elsewhere, which reads as
    /// absent (§11 Isolation).
    /// </summary>
    private string? OwnConfiguration(TeamSpaceId teamSpaceId, string file) => teamSpaces.OwnFile(teamSpaceId, file);

    /// <summary>
    /// Whether this <c>config.yaml</c> is a file of the team space without content: a valid, empty configuration (nothing
    /// is read, so nothing blocks). The file system cannot tell an empty file from a named pipe without opening it, so a
    /// pipe reads as empty too, and is never opened.
    /// </summary>
    private bool EmptyConfiguration(TeamSpaceId teamSpaceId, string file)
    {
        try
        {
            var real = TeamFiles.RealPath(file);
            var info = new FileInfo(real);
            return info.Exists && info.Length == 0 && teamSpaces.Within(teamSpaceId, real);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
