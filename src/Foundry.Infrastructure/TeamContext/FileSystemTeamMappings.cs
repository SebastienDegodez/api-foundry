using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads the sections <c>gherkin</c> and <c>traffic</c> of each team space's
/// <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/mappings.yaml</c> (E1.3, E2.4, PRD §10, §14), read again at each call:
/// the scenario references (<c>scenarios</c>, each a <c>ref</c> and an <c>operation</c>) and the step patterns
/// (<c>steps</c>, each a <c>pattern</c> and an <c>operation</c>); the flows bound to an API, each a <c>service</c>, an
/// <c>api</c> and a <c>version</c>; each in file order. Anti-Corruption Layer: no YAML or file-system type leaves it. No
/// file, no section, a file larger than <see cref="Largest"/> bytes, one whose real path leaves the team space's folder
/// (§11 Isolation) or one that cannot be read reads as no mapping; an entry without source or operation, without service,
/// API or version, or naming no valid API, is skipped alone; a version is read as written (<c>1.10</c> stays
/// <c>1.10</c>). Never fails the list it serves.
/// </summary>
public sealed class FileSystemTeamMappings : ITeamTrafficMappingsGateway, ITeamMappingsGateway
{
    /// <summary>The largest mappings file read, in bytes.</summary>
    internal const long Largest = 1_048_576;

    private const string MappingsFile = "mappings.yaml";

    private readonly TeamSpaceFolders teamSpaces;

    public FileSystemTeamMappings(string directory)
    {
        teamSpaces = new TeamSpaceFolders(directory);
    }

    public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => TrafficOf(Section(teamSpaceId, "traffic"));

    /// <summary>The async twin of <see cref="Traffic"/>: the same flows, the file read without blocking.</summary>
    public async ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        TrafficOf(await SectionAsync(teamSpaceId, "traffic", cancellationToken));

    private static TrafficMappings TrafficOf(YamlNode? traffic) =>
        traffic is not null
            ? new TrafficMappings([.. traffic.Elements().Select(Mapping).OfType<TrafficMapping>()])
            : TrafficMappings.None();

    /// <summary>
    /// Its section <c>gherkin</c> (E1.3): the scenario references and the step patterns, each linked to an operation; an
    /// entry whose source or operation is not a text, or is blank, is skipped alone.
    /// </summary>
    public GherkinMappings Gherkin(TeamSpaceId teamSpaceId) => GherkinOf(Section(teamSpaceId, "gherkin"));

    /// <summary>The async twin of <see cref="Gherkin"/>: the same mappings, the file read without blocking.</summary>
    public async ValueTask<GherkinMappings> GherkinAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        GherkinOf(await SectionAsync(teamSpaceId, "gherkin", cancellationToken));

    private static GherkinMappings GherkinOf(YamlNode? gherkin) =>
        gherkin is not null
            ? new GherkinMappings(GherkinEntries(gherkin.Field("scenarios"), "ref"), GherkinEntries(gherkin.Field("steps"), "pattern"))
            : GherkinMappings.None();

    /// <summary>
    /// A section of the team space's own mappings file; none without file or section, for a file too large, linked out
    /// of the team space or unreadable.
    /// </summary>
    private YamlNode? Section(TeamSpaceId teamSpaceId, string section)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(teamSpaces.FoundryFolder(teamSpaceId), MappingsFile);
        if (teamSpaces.OwnFile(teamSpaceId, file) is not { } own)
        {
            return null;
        }

        try
        {
            // Inside the try: the file may be removed or replaced between the check and the read.
            return new FileInfo(own).Length > Largest ? null : TeamYaml.ReadFirstDocument(own).Field(section);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The async twin of <see cref="Section"/>: the same section, the file read without blocking.</summary>
    private async Task<YamlNode?> SectionAsync(TeamSpaceId teamSpaceId, string section, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(teamSpaces.FoundryFolder(teamSpaceId), MappingsFile);
        if (teamSpaces.OwnFile(teamSpaceId, file) is not { } own)
        {
            return null;
        }

        try
        {
            // Inside the try: the file may be removed or replaced between the check and the read.
            return new FileInfo(own).Length > Largest ? null : (await TeamYaml.ReadFirstDocumentAsync(own, cancellationToken)).Field(section);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The entries of a list of the section <c>gherkin</c> with a source and an operation, in file order.</summary>
    private static ValueList<GherkinMapping> GherkinEntries(YamlNode? entries, string source) =>
        [.. entries.Elements()
            .Where(entry => entry is YamlMappingNode)
            .Select(entry => (Source: Text(entry, source), Operation: Text(entry, "operation")))
            .Where(entry => entry.Source is not null && entry.Operation is not null)
            .Select(entry => new GherkinMapping(entry.Source!, new OperationKey(entry.Operation!)))];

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
