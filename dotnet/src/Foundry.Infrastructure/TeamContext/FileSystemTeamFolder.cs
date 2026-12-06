using Foundry.Application.Shared.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads each team space's <c>.foundry/</c> folder under one directory: <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/</c>
/// (PRD §10). Anti-Corruption Layer: no YAML or file-system type leaves it. A missing folder or file reads as the
/// standard settings. A <c>config.yaml</c> that is not a regular file, or whose real path leaves its team space's folder
/// (a symbolic link to another team's file, §11 Isolation), reads as absent. A <c>config.yaml</c> that is not YAML, or
/// not UTF-8 text, is refused with <see cref="IOException"/>.
/// </summary>
/// <remarks>
/// Port of Java's <c>FileSystemTeamFolder</c>, for now its traffic part (<see cref="ITeamTrafficSettingsGateway"/>, EP-012). The
/// other ports Java implements here (<c>TeamFolder</c>: configuration, dictionaries, memory, disabled algorithms;
/// <c>TeamRepositories</c>, <c>TeamFolderFiles</c>, <c>TeamContractSources</c>, <c>TeamDivergenceSettings</c>,
/// <c>TeamAiChoices</c>) come with the team context (M4), on the same helpers: <see cref="OwnConfiguration"/>,
/// and <see cref="TeamYaml"/>.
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
        if (OwnConfiguration(teamSpaceId, file) is not { } own)
        {
            return TrafficSettings.Standard();
        }

        var traffic = TeamYaml.ReadFirstDocument(own).Field("traffic");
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

        return TeamYaml.ReadFirstDocument(own).Field("traffic").Field("enabled").Boolean() == false ? ReceptionSwitch.Off : ReceptionSwitch.On;
    }

    /// <summary>The texts among the items of a list (or the values of a mapping), in their order.</summary>
    private static List<string> Texts(YamlNode? names) =>
        names.Elements().Where(name => name.IsText()).Select(name => ((YamlScalarNode)name).Value!).ToList();

    private string FoundryFolder(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value, FoundryFolderName);

    /// <summary>
    /// The real path of this <c>config.yaml</c> when it is a regular file that stays in the team space's folder, the
    /// path then read (the file checked is the file read); <see langword="null"/> for one linked elsewhere, which reads as
    /// absent (§11 Isolation).
    /// </summary>
    private string? OwnConfiguration(TeamSpaceId teamSpaceId, string file) =>
        TeamFiles.RegularFile(file) is { } real && TeamFolder(teamSpaceId) is { } folder && TeamFiles.StartsWith(real, folder)
            ? real
            : null;

    private string? TeamFolder(TeamSpaceId teamSpaceId)
    {
        try
        {
            return TeamFiles.RealPath(Path.Combine(directory, teamSpaceId.Value));
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
