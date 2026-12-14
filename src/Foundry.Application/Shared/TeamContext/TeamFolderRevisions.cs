using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// The revisions of a team space's folder (E5.3, E4.2, E4.7, PRD §19): the file of a dictionary, the confidence threshold,
/// a memory file a learned value is promoted to, a dictionary a traffic value is added to, and the settings of the Settings
/// screen. Each reads what it needs from <see cref="ITeamFolderRevisionSources"/> in the order the revision needs it, and
/// decides with the domain types. An edit a generation could not read is refused: a blank line of a dictionary
/// (<see cref="DictionaryLineEmptyException"/>), a dictionary of another shape (<see cref="DictionaryNotReadableException"/>),
/// a threshold out of its range (<see cref="ConfidenceThresholdInvalidException"/>); a dictionary the team space does not have
/// is <see cref="DictionaryNotFoundException"/> (§11 Isolation); a value observed in traffic is added to a dictionary as its
/// last line (E4.7), a threshold edit without a configuration of its own is <see cref="ConfigurationNotFoundException"/>; the
/// settings of the Settings screen revise the configuration line by line. An edited dictionary is written with the line
/// endings of its file. It writes nothing.
/// </summary>
internal static class TeamFolderRevisions
{
    private const string Dictionaries = ".foundry/dictionaries/";
    private const string Configuration = ".foundry/config.yaml";
    private const string MemoryFolder = ".foundry/memory/";

    /// <summary>The dictionary of the team space with this edited text.</summary>
    internal static TeamFolderRevision Dictionary(
        ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId, string dictionary, string text)
    {
        if (string.IsNullOrWhiteSpace(dictionary))
        {
            throw new DictionaryNotFoundException(dictionary);
        }

        var name = new DictionaryName(dictionary);
        var current = sources.DictionaryText(teamSpaceId, name) ?? throw new DictionaryNotFoundException(name.Value);
        var revised = new DictionaryText(text).CheckedFor(name).WrittenLike(current);
        sources.ReadDictionary(name, revised.Value);
        return new TeamFolderRevision(Dictionaries + name.Value, current, revised.Value);
    }

    /// <summary>The configuration of the team space with this confidence threshold, only the threshold's line changed.</summary>
    internal static TeamFolderRevision ConfidenceThreshold(ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId, string threshold)
    {
        var current = new ConfigurationText(sources.ConfigurationTextOf(teamSpaceId) ?? throw new ConfigurationNotFoundException());
        var revised = current.WithThreshold(Foundry.Domain.TeamContext.ConfidenceThreshold.Written(threshold));
        return new TeamFolderRevision(Configuration, current.Value, revised.Value);
    }

    /// <summary>
    /// The memory file of the team space with this learned value added (E4.2): the first file of <c>.foundry/memory/</c>
    /// whose field is the value's, or <c>.foundry/memory/&lt;field&gt;.yaml</c> created; refused with
    /// <see cref="LearnedValueNotFoundException"/> unless the team space's memory proposes the value, and with
    /// <see cref="MemoryFileNotReadableException"/> when the revised file would not read as a generation reads it.
    /// </summary>
    internal static TeamFolderRevision Memory(ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId, string field, string value)
    {
        var memoryFiles = new MemoryFiles(sources.ReadMemory(teamSpaceId).ToValueList());
        var learned = LearnedValue.Named(field, value);
        var proposed = learned is not null && sources.Memory(teamSpaceId).Proposal(learned, memoryFiles) is not null
            ? learned
            : throw new LearnedValueNotFoundException(field, value);
        var existing = memoryFiles.FileFor(proposed.Field);
        var name = existing ?? memoryFiles.NewFileFor(proposed.Field);
        var current = (existing is null ? null : sources.MemoryText(teamSpaceId, existing)) ?? "";
        var revised = current.Length == 0 ? MemoryText.Created(proposed) : new MemoryText(current).Adding(proposed.Value);
        Readable(sources, name, revised.Value);
        return new TeamFolderRevision(MemoryFolder + name.Value, current, revised.Value);
    }

    /// <summary>
    /// The dictionary of the team space with this value added as its last line (E4.7): a CSV line, or a YAML list item
    /// written like its last one. Only the added line is checked: a value blank, longer than a memory value or holding a
    /// control character is <see cref="DictionaryNotReadableException"/>. The current text is kept byte for byte, a blank
    /// line or a mixed line ending included, so the pull request shows only the added line; the revised dictionary must read
    /// as a generation reads it, else <see cref="DictionaryNotReadableException"/>.
    /// </summary>
    internal static TeamFolderRevision DictionaryValue(
        ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId, string? dictionary, string? value)
    {
        if (string.IsNullOrWhiteSpace(dictionary))
        {
            throw new DictionaryNotFoundException(dictionary ?? "null");
        }

        var name = new DictionaryName(dictionary);
        var current = sources.DictionaryText(teamSpaceId, name) ?? throw new DictionaryNotFoundException(dictionary);
        var added = MemoryValue.Named(value) ?? throw new DictionaryNotReadableException(name);
        var revised = new DictionaryText(current).Adding(name, added);
        sources.ReadDictionary(name, revised.Value);
        return new TeamFolderRevision(Dictionaries + name.Value, current, revised.Value);
    }

    /// <summary>
    /// The configuration of the team space with the settings given (PRD §19, §10): its pull request language
    /// (<see cref="PullRequestLanguageNotSupportedException"/> unless <c>fr</c> or <c>en</c>) and the retention of its traffic
    /// (<see cref="RetentionDaysInvalidException"/> outside 1 to 30 days), only their lines changed; a setting left out
    /// (none) keeps its line. The revised text is read back as Foundry reads it at run time: unless it is one YAML document
    /// whose language and retention are the ones intended (the given ones, the others as they were), it is
    /// <see cref="ConfigurationNotEditableException"/> and nothing is prepared.
    /// </summary>
    internal static TeamFolderRevision SpaceSettings(
        ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId, string? language, string? retentionDays)
    {
        var current = new ConfigurationText(sources.ConfigurationTextOf(teamSpaceId) ?? throw new ConfigurationNotFoundException());
        var newLanguage = language is null ? null : new PullRequestLanguage(language);
        var newRetention = retentionDays is null ? null : RetentionDays.Written(retentionDays);
        var languaged = newLanguage is null ? current : current.WithLanguage(newLanguage);
        var revised = newRetention is null ? languaged : languaged.WithRetention(newRetention);
        var before = sources.ReadConfiguration(current.Value);
        var after = sources.ReadConfiguration(revised.Value);
        var intended = IntendedSettings.Of(newLanguage, newRetention, before.Language, before.RetentionWritten)
            .ReadBackAs(after.SingleDocument, after.Language, after.RetentionWritten);
        return intended
            ? new TeamFolderRevision(Configuration, current.Value, revised.Value)
            : throw new ConfigurationNotEditableException();
    }

    private static void Readable(ITeamFolderRevisionSources sources, DictionaryName name, string text)
    {
        try
        {
            sources.ReadDictionary(name, text);
        }
        catch (DictionaryNotReadableException)
        {
            throw new MemoryFileNotReadableException(name);
        }
    }

    /// <summary>The async twin of <see cref="Dictionary"/>: the same reads, in the same order, awaited.</summary>
    internal static async ValueTask<TeamFolderRevision> DictionaryAsync(
        DictionaryReads reads, TeamSpaceId teamSpaceId, string dictionary, string text, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dictionary))
        {
            throw new DictionaryNotFoundException(dictionary);
        }

        var name = new DictionaryName(dictionary);
        var current = await reads.Text(teamSpaceId, name, cancellationToken) ?? throw new DictionaryNotFoundException(name.Value);
        var revised = new DictionaryText(text).CheckedFor(name).WrittenLike(current);
        await reads.Read(name, revised.Value, cancellationToken);
        return new TeamFolderRevision(Dictionaries + name.Value, current, revised.Value);
    }

    /// <summary>The async twin of <see cref="ConfidenceThreshold"/>.</summary>
    internal static async ValueTask<TeamFolderRevision> ConfidenceThresholdAsync(
        ConfigurationReads reads, TeamSpaceId teamSpaceId, string threshold, CancellationToken cancellationToken)
    {
        var current = new ConfigurationText(await reads.Text(teamSpaceId, cancellationToken) ?? throw new ConfigurationNotFoundException());
        var revised = current.WithThreshold(Foundry.Domain.TeamContext.ConfidenceThreshold.Written(threshold));
        return new TeamFolderRevision(Configuration, current.Value, revised.Value);
    }

    /// <summary>The async twin of <see cref="Memory"/>.</summary>
    internal static async ValueTask<TeamFolderRevision> MemoryAsync(
        MemoryReads reads, TeamSpaceId teamSpaceId, string field, string value, CancellationToken cancellationToken)
    {
        var memoryFiles = new MemoryFiles((await reads.Files(teamSpaceId, cancellationToken)).ToValueList());
        var learned = LearnedValue.Named(field, value);
        var proposed = learned is not null && (await reads.Remembered(teamSpaceId, cancellationToken)).Proposal(learned, memoryFiles) is not null
            ? learned
            : throw new LearnedValueNotFoundException(field, value);
        var existing = memoryFiles.FileFor(proposed.Field);
        var name = existing ?? memoryFiles.NewFileFor(proposed.Field);
        var current = (existing is null ? null : await reads.Text(teamSpaceId, existing, cancellationToken)) ?? "";
        var revised = current.Length == 0 ? MemoryText.Created(proposed) : new MemoryText(current).Adding(proposed.Value);
        await ReadableAsync(reads.Read, name, revised.Value, cancellationToken);
        return new TeamFolderRevision(MemoryFolder + name.Value, current, revised.Value);
    }

    /// <summary>The async twin of <see cref="DictionaryValue"/>.</summary>
    internal static async ValueTask<TeamFolderRevision> DictionaryValueAsync(
        DictionaryReads reads, TeamSpaceId teamSpaceId, string? dictionary, string? value, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dictionary))
        {
            throw new DictionaryNotFoundException(dictionary ?? "null");
        }

        var name = new DictionaryName(dictionary);
        var current = await reads.Text(teamSpaceId, name, cancellationToken) ?? throw new DictionaryNotFoundException(dictionary);
        var added = MemoryValue.Named(value) ?? throw new DictionaryNotReadableException(name);
        var revised = new DictionaryText(current).Adding(name, added);
        await reads.Read(name, revised.Value, cancellationToken);
        return new TeamFolderRevision(Dictionaries + name.Value, current, revised.Value);
    }

    /// <summary>The async twin of <see cref="SpaceSettings"/>.</summary>
    internal static async ValueTask<TeamFolderRevision> SpaceSettingsAsync(
        ConfigurationReads reads, TeamSpaceId teamSpaceId, string? language, string? retentionDays, CancellationToken cancellationToken)
    {
        var current = new ConfigurationText(await reads.Text(teamSpaceId, cancellationToken) ?? throw new ConfigurationNotFoundException());
        var newLanguage = language is null ? null : new PullRequestLanguage(language);
        var newRetention = retentionDays is null ? null : RetentionDays.Written(retentionDays);
        var languaged = newLanguage is null ? current : current.WithLanguage(newLanguage);
        var revised = newRetention is null ? languaged : languaged.WithRetention(newRetention);
        var before = await reads.Read(current.Value, cancellationToken);
        var after = await reads.Read(revised.Value, cancellationToken);
        var intended = IntendedSettings.Of(newLanguage, newRetention, before.Language, before.RetentionWritten)
            .ReadBackAs(after.SingleDocument, after.Language, after.RetentionWritten);
        return intended
            ? new TeamFolderRevision(Configuration, current.Value, revised.Value)
            : throw new ConfigurationNotEditableException();
    }

    private static async ValueTask ReadableAsync(
        Func<DictionaryName, string, CancellationToken, ValueTask<TeamDictionary>> read, DictionaryName name, string text,
        CancellationToken cancellationToken)
    {
        try
        {
            await read(name, text, cancellationToken);
        }
        catch (DictionaryNotReadableException)
        {
            throw new MemoryFileNotReadableException(name);
        }
    }
}
