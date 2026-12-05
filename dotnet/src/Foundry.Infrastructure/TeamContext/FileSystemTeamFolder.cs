using Foundry.Application.Shared.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Shared.Yaml;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads each team space's <c>.foundry/</c> folder under one directory: <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/</c>
/// (PRD §10). Anti-Corruption Layer: no YAML or file-system type leaves it. A missing folder or file reads as the
/// standard settings. A <c>config.yaml</c> that is not a regular file, or whose real path leaves its team space's folder
/// (a symbolic link to another team's file, §11 Isolation), reads as absent. A <c>config.yaml</c> that is not YAML, or
/// not UTF-8 text, is refused with <see cref="IOException"/> (Java's <c>UncheckedIOException</c>).
/// </summary>
/// <remarks>
/// Port of Java's <c>FileSystemTeamFolder</c>, for now its traffic part (<see cref="ITeamTrafficSettingsGateway"/>, EP-012). The
/// other ports Java implements here (<c>TeamFolder</c>: configuration, dictionaries, memory, disabled algorithms;
/// <c>TeamRepositories</c>, <c>TeamFolderFiles</c>, <c>TeamContractSources</c>, <c>TeamDivergenceSettings</c>,
/// <c>TeamAiChoices</c>) come with the team context (M4), on the same helpers: <see cref="OwnConfiguration"/>,
/// <see cref="Read"/> and <see cref="JacksonYaml"/>.
/// </remarks>
public sealed class FileSystemTeamFolder : ITeamTrafficSettingsGateway
{
    private const string FoundryFolderName = ".foundry";
    private const string ConfigurationFile = "config.yaml";

    private readonly string directory;

    public FileSystemTeamFolder(string directory)
    {
        ArgumentNullException.ThrowIfNull(directory);
        this.directory = directory;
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
        if (!OwnConfiguration(teamSpaceId, file))
        {
            return TrafficSettings.Standard();
        }

        var traffic = Read(file).Path("traffic");
        var aliases = traffic.Path("bodyAliases");
        var days = traffic.Path("retentionDays");
        return new TrafficSettings(
            BodyAttributes.WithAliases(Texts(aliases.Path("request")), Texts(aliases.Path("response"))),
            days.CanConvertToLong && days.IsIntegralNumber && RetentionPeriod.Allows(days.AsLong)
                ? RetentionPeriod.OfDays(days.AsLong)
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
        if (!OwnConfiguration(teamSpaceId, file))
        {
            return ReceptionSwitch.On;
        }

        var enabled = Read(file).Path("traffic").Path("enabled");
        return enabled.IsBoolean && !enabled.BooleanValue ? ReceptionSwitch.Off : ReceptionSwitch.On;
    }

    /// <summary>The texts among the items of a list (or the values of a mapping), in their order.</summary>
    private static List<string> Texts(JacksonNode names) =>
        names.Elements.Where(name => name.IsTextual).Select(name => name.TextValue!).ToList();

    private string FoundryFolder(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value, FoundryFolderName);

    /// <summary>
    /// The tree of a YAML file, as Jackson's <c>readTree</c> reads it, streamed: a bounded prefix, whatever the file's
    /// size; refused with <see cref="IOException"/>.
    /// </summary>
    private static JacksonNode Read(string file)
    {
        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize: 0);
            return JacksonYaml.ReadTree(stream);
        }
        catch (UnauthorizedAccessException denied)
        {
            throw new IOException(denied.Message, denied);
        }
    }

    /// <summary>
    /// Whether this <c>config.yaml</c> is a regular file whose real path stays in the team space's folder: one linked
    /// elsewhere reads as absent (§11 Isolation).
    /// </summary>
    private bool OwnConfiguration(TeamSpaceId teamSpaceId, string file) =>
        TeamFiles.IsRegularFile(file)
        && TeamFiles.StartsWith(TeamFiles.RealPath(file), TeamFiles.RealPath(Path.Combine(directory, teamSpaceId.Value)));
}
