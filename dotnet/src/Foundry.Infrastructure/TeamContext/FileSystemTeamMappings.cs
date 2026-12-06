using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads the section <c>traffic</c> of each team space's <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/mappings.yaml</c>
/// (E2.4, PRD §10, §14), read again at each call: the flows bound to an API, each a <c>service</c>, an <c>api</c> and a
/// <c>version</c>, in file order. Anti-Corruption Layer: no YAML or file-system type leaves it. No file, no section, a
/// file larger than <see cref="Largest"/> bytes, one whose real path leaves the team space's folder (§11 Isolation) or
/// one that cannot be read reads as no mapping; an entry without service, API or version, or naming no valid API, is
/// skipped alone; a version is read as written (<c>1.10</c> stays <c>1.10</c>). Never fails the list it serves.
/// </summary>
public sealed class FileSystemTeamMappings : ITeamTrafficMappingsGateway
{
    /// <summary>The largest mappings file read, in bytes.</summary>
    internal const long Largest = 1_048_576;

    private const string MappingsFile = "mappings.yaml";

    private readonly TeamSpaceFolders teamSpaces;

    public FileSystemTeamMappings(string directory)
    {
        teamSpaces = new TeamSpaceFolders(directory);
    }

    public TrafficMappings Traffic(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(teamSpaces.FoundryFolder(teamSpaceId), MappingsFile);
        if (teamSpaces.OwnFile(teamSpaceId, file) is not { } own)
        {
            return TrafficMappings.None();
        }

        try
        {
            // Inside the try: the file may be removed or replaced between the check and the read.
            if (new FileInfo(own).Length > Largest)
            {
                return TrafficMappings.None();
            }

            return new TrafficMappings([.. TeamYaml.ReadFirstDocument(own).Field("traffic").Elements().Select(Mapping).OfType<TrafficMapping>()]);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return TrafficMappings.None();
        }
    }

    /// <summary>One entry; none when it lacks a service, an API or a version, or names no valid API.</summary>
    private static TrafficMapping? Mapping(YamlNode entry)
    {
        if (Text(entry, "service") is not { } service || Text(entry, "api") is not { } api || Text(entry, "version") is not { } version)
        {
            return null;
        }

        try
        {
            return new TrafficMapping(service, ApiIdentity.Of(api, version));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>The scalar of a field, as written and trimmed; none for a missing field, a collection, a null or a blank text.</summary>
    private static string? Text(YamlNode entry, string field) =>
        entry.Field(field).ScalarText()?.Trim() is { Length: > 0 } text ? text : null;
}
