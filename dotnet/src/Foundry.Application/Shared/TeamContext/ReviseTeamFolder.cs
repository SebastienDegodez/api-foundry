using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Published query: a file of a team space's folder revised by an edit, a dictionary, the confidence threshold (E5.3) or a
/// memory file a learned value is promoted to (E4.2). An edit a generation could not read is refused: a blank line of a
/// dictionary (<see cref="DictionaryLineEmptyException"/>), a dictionary of another shape
/// (<see cref="DictionaryNotReadableException"/>), a threshold out of its range (<see cref="ConfidenceThresholdInvalidException"/>);
/// a dictionary the team space does not have is <see cref="DictionaryNotFoundException"/> (§11 Isolation); a value observed
/// in traffic is added to a dictionary as its last line (E4.7), a threshold edit without a configuration of its own is
/// <see cref="ConfigurationNotFoundException"/>; the settings of the Settings screen revise the configuration line by line.
/// An edited dictionary is written with the line endings of its file. It writes nothing.
/// </summary>
public sealed class ReviseTeamFolder
{
    private const string Dictionaries = ".foundry/dictionaries/";
    private const string Configuration = ".foundry/config.yaml";
    private const string MemoryFolder = ".foundry/memory/";

    private readonly ITeamFolderFilesGateway files;
    private readonly Func<TeamSpaceId, IReadOnlyList<TeamDictionary>> promoted;
    private readonly IMemoryJournalGateway journal;

    public ReviseTeamFolder(ITeamFolderFilesGateway files)
        : this(files, _ => [], IMemoryJournalGateway.None())
    {
    }

    /// <summary>The same revisions, and that of a memory file (E4.2).</summary>
    public ReviseTeamFolder(ITeamFolderFilesGateway files, ITeamFolderGateway folder, IMemoryJournalGateway journal)
        : this(files, folder.ReadMemory, journal)
    {
    }

    private ReviseTeamFolder(ITeamFolderFilesGateway files, Func<TeamSpaceId, IReadOnlyList<TeamDictionary>> promoted,
        IMemoryJournalGateway journal)
    {
        this.files = files;
        this.promoted = promoted;
        this.journal = journal;
    }

    /// <summary>The dictionary of the team space with this edited text.</summary>
    public TeamFolderRevision Dictionary(TeamSpaceId teamSpaceId, string dictionary, string text)
    {
        if (string.IsNullOrWhiteSpace(dictionary))
        {
            throw new DictionaryNotFoundException(dictionary);
        }

        var name = new DictionaryName(dictionary);
        var current = files.DictionaryText(teamSpaceId, name) ?? throw new DictionaryNotFoundException(name.Value);
        var revised = new DictionaryText(text).CheckedFor(name).WrittenLike(current);
        files.ReadDictionary(name, revised.Value);
        return new TeamFolderRevision(Dictionaries + name.Value, current, revised.Value);
    }

    /// <summary>The configuration of the team space with this confidence threshold, only the threshold's line changed.</summary>
    public TeamFolderRevision ConfidenceThreshold(TeamSpaceId teamSpaceId, string threshold)
    {
        var current = new ConfigurationText(files.ConfigurationTextOf(teamSpaceId) ?? throw new ConfigurationNotFoundException());
        var revised = current.WithThreshold(Foundry.Domain.TeamContext.ConfidenceThreshold.Written(threshold));
        return new TeamFolderRevision(Configuration, current.Value, revised.Value);
    }

    /// <summary>
    /// The memory file of the team space with this learned value added (E4.2): the first file of <c>.foundry/memory/</c>
    /// whose field is the value's, or <c>.foundry/memory/&lt;field&gt;.yaml</c> created; refused with
    /// <see cref="LearnedValueNotFoundException"/> unless the team space's memory proposes the value, and with
    /// <see cref="MemoryFileNotReadableException"/> when the revised file would not read as a generation reads it.
    /// </summary>
    public TeamFolderRevision Memory(TeamSpaceId teamSpaceId, string field, string value)
    {
        var memoryFiles = new MemoryFiles(promoted(teamSpaceId).ToValueList());
        var learned = LearnedValue.Named(field, value);
        var proposed = learned is not null && journal.Memory(teamSpaceId).Proposal(learned, memoryFiles) is not null
            ? learned
            : throw new LearnedValueNotFoundException(field, value);
        var existing = memoryFiles.FileFor(proposed.Field);
        var name = existing ?? memoryFiles.NewFileFor(proposed.Field);
        var current = (existing is null ? null : files.MemoryText(teamSpaceId, existing)) ?? "";
        var revised = current.Length == 0 ? MemoryText.Created(proposed) : new MemoryText(current).Adding(proposed.Value);
        Readable(name, revised.Value);
        return new TeamFolderRevision(MemoryFolder + name.Value, current, revised.Value);
    }

    /// <summary>
    /// The dictionary of the team space with this value added as its last line (E4.7): a CSV line, or a YAML list item
    /// written like its last one. Only the added line is checked: a value blank, longer than a memory value or holding a
    /// control character is <see cref="DictionaryNotReadableException"/>. The current text is kept byte for byte, a blank
    /// line or a mixed line ending included, so the pull request shows only the added line; the revised dictionary must read
    /// as a generation reads it, else <see cref="DictionaryNotReadableException"/>.
    /// </summary>
    public TeamFolderRevision DictionaryValue(TeamSpaceId teamSpaceId, string? dictionary, string? value)
    {
        if (string.IsNullOrWhiteSpace(dictionary))
        {
            // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
            throw new DictionaryNotFoundException(dictionary ?? "null");
        }

        var name = new DictionaryName(dictionary);
        var current = files.DictionaryText(teamSpaceId, name) ?? throw new DictionaryNotFoundException(dictionary);
        var added = MemoryValue.Named(value) ?? throw new DictionaryNotReadableException(name);
        var revised = new DictionaryText(current).Adding(name, added);
        files.ReadDictionary(name, revised.Value);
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
    public TeamFolderRevision SpaceSettings(TeamSpaceId teamSpaceId, string? language, string? retentionDays)
    {
        var current = new ConfigurationText(files.ConfigurationTextOf(teamSpaceId) ?? throw new ConfigurationNotFoundException());
        var newLanguage = language is null ? null : new PullRequestLanguage(language);
        var newRetention = retentionDays is null ? null : RetentionDays.Written(retentionDays);
        var languaged = newLanguage is null ? current : current.WithLanguage(newLanguage);
        var revised = newRetention is null ? languaged : languaged.WithRetention(newRetention);
        var before = files.ReadConfiguration(current.Value);
        var after = files.ReadConfiguration(revised.Value);
        var intended = after.SingleDocument
            && after.Language == (newLanguage?.Code ?? before.Language)
            && after.RetentionWritten == (newRetention?.Text() ?? before.RetentionWritten);
        return intended
            ? new TeamFolderRevision(Configuration, current.Value, revised.Value)
            : throw new ConfigurationNotEditableException();
    }

    private void Readable(DictionaryName name, string text)
    {
        try
        {
            files.ReadDictionary(name, text);
        }
        catch (DictionaryNotReadableException)
        {
            throw new MemoryFileNotReadableException(name);
        }
    }
}
