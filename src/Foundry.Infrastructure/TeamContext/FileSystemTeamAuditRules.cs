using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads each team space's <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/rules/audit.yaml</c> (E1.18, PRD §10), read
/// again at each call:
/// <code>
/// version: 3            # the version of the team's ruleset, from 1 (1 when absent)
/// sets: [security]      # the sets of rules turned on, optional
/// levels:               # the setting of some rules, optional
///   audit.error-responses: warning
///   audit.naming: disabled
/// </code>
/// Anti-Corruption Layer: no YAML or file-system type leaves it. No file reads as none. A file whose real path leaves its
/// team space's folder (a symbolic link, §11 Isolation), a link to nothing, a file that cannot be read, an empty file, or
/// a file of another shape (not a mapping, a key written twice, a version that is not a whole number from 1 within an
/// <see cref="int"/>, sets that are not a list of names, levels that are not a mapping of names) is refused with
/// <see cref="AuditRulesNotReadableException"/>. What the names mean is Contract governance's business.
/// </summary>
public sealed class FileSystemTeamAuditRules : ITeamAuditRulesGateway
{
    private readonly TeamSpaceFolders teamSpaces;

    public FileSystemTeamAuditRules(string directory)
    {
        teamSpaces = new TeamSpaceFolders(directory);
    }

    public AuditRuleChoices? Read(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(teamSpaces.FoundryFolder(teamSpaceId), "rules", "audit.yaml");
        if (!TeamSpaceFolders.Exists(file))
        {
            return null;
        }

        var rules = Rules(teamSpaceId, file) as YamlMappingNode ?? throw new AuditRulesNotReadableException();
        return new AuditRuleChoices(Version(rules.Field("version")), Sets(rules.Field("sets")), Levels(rules.Field("levels")));
    }

    /// <summary>The async twin of <see cref="Read"/>: the same rules, the file read without blocking.</summary>
    public async ValueTask<AuditRuleChoices?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(teamSpaces.FoundryFolder(teamSpaceId), "rules", "audit.yaml");
        if (!TeamSpaceFolders.Exists(file))
        {
            return null;
        }

        var document = await RulesAsync(teamSpaceId, file, cancellationToken);
        var rules = document as YamlMappingNode ?? throw new AuditRulesNotReadableException();
        return new AuditRuleChoices(Version(rules.Field("version")), Sets(rules.Field("sets")), Levels(rules.Field("levels")));
    }

    private YamlNode? Rules(TeamSpaceId teamSpaceId, string file)
    {
        try
        {
            return teamSpaces.OwnFile(teamSpaceId, file) is { } own
                ? TeamYaml.ReadFirstDocument(own, uniqueKeys: true)
                : throw new AuditRulesNotReadableException();
        }
        catch (IOException unreadable)
        {
            throw new AuditRulesNotReadableException(unreadable);
        }
    }

    private async Task<YamlNode?> RulesAsync(TeamSpaceId teamSpaceId, string file, CancellationToken cancellationToken)
    {
        try
        {
            return teamSpaces.OwnFile(teamSpaceId, file) is { } own
                ? await TeamYaml.ReadFirstDocumentAsync(own, cancellationToken, uniqueKeys: true)
                : throw new AuditRulesNotReadableException();
        }
        catch (IOException unreadable)
        {
            throw new AuditRulesNotReadableException(unreadable);
        }
    }

    private static int Version(YamlNode? version) => version switch
    {
        null => 1,
        _ when version.Integer() is { } whole && whole is >= 1 and <= int.MaxValue => (int)whole,
        _ => throw new AuditRulesNotReadableException(),
    };

    private static List<string> Sets(YamlNode? sets) => sets switch
    {
        null => [],
        _ when sets.IsNull() => [],
        YamlSequenceNode names => [.. names.Children.Select(Text)],
        _ => throw new AuditRulesNotReadableException(),
    };

    private static OrderedDictionary<string, string> Levels(YamlNode? levels)
    {
        if (levels is null || levels.IsNull())
        {
            return new(StringComparer.Ordinal);
        }

        if (levels is not YamlMappingNode rules)
        {
            throw new AuditRulesNotReadableException();
        }

        var read = new OrderedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (rule, level) in rules.Children)
        {
            read[((YamlScalarNode)rule).Value ?? string.Empty] = Text(level);
        }

        return read;
    }

    private static string Text(YamlNode node) =>
        node.IsText() ? ((YamlScalarNode)node).Value! : throw new AuditRulesNotReadableException();
}
