using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// An edit of a team space's folder a person wants to open as a pull request (E5.3): a dictionary, the confidence
/// threshold, or a learned value promoted into the memory (E4.2), or a value observed in traffic added to its dictionary
/// (E4.7). Team context revises it. The Java sealed interface <c>TeamFolderEdit</c>, an abstract record here.
/// </summary>
public abstract record TeamFolderEdit
{
    private protected TeamFolderEdit()
    {
    }

    public abstract TeamFolderRevision RevisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId);

    /// <summary>
    /// The no-secret check of E1.10 on the revised file and the pull request text: strict, any secret refused with
    /// <c>DeliveryBlocked</c>, for what a person did not write in the team folder themselves (a learned value, a value
    /// observed in traffic, the configuration).
    /// </summary>
    public virtual CheckResult SecretCheck(RevisedFile file, PullRequestText description) => file.SecretCheck(description);
}

/// <summary>
/// A dictionary of the team folder and its whole edited text (E5.3), written by a person: the team's own test data, where
/// a credential is only flagged (E1.10, PO decision: the team handles it, Foundry signals it).
/// </summary>
public sealed record DictionaryEdit(string Dictionary, string Text) : TeamFolderEdit
{
    public override TeamFolderRevision RevisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId) =>
        revise.Dictionary(teamSpaceId, Dictionary, Text);

    public override CheckResult SecretCheck(RevisedFile file, PullRequestText description) =>
        file.SecretCheckOfTestData(description);
}

/// <summary>The confidence threshold of the team, as the person typed it (E5.3).</summary>
public sealed record ConfidenceThresholdEdit(string Threshold) : TeamFolderEdit
{
    public override TeamFolderRevision RevisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId) =>
        revise.ConfidenceThreshold(teamSpaceId, Threshold);
}

/// <summary>
/// A learned value a person promotes into <c>.foundry/memory/</c> by a pull request (E4.2): its field and its value, as the
/// team memory proposes them.
/// </summary>
public sealed record MemoryPromotion(string Field, string Value) : TeamFolderEdit
{
    public override TeamFolderRevision RevisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId) =>
        revise.Memory(teamSpaceId, Field, Value);
}

/// <summary>
/// A value observed in traffic a person promotes into the dictionary it is proposed to, by a pull request (E4.7): that
/// dictionary and the value.
/// </summary>
public sealed record DictionaryAddition(string? Dictionary, string? Value) : TeamFolderEdit
{
    public override TeamFolderRevision RevisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId) =>
        revise.DictionaryValue(teamSpaceId, Dictionary, Value);
}

/// <summary>
/// The settings of the Settings screen a person changed (PRD §19, §10): the pull request language and the retention of the
/// team space's traffic, as typed, each none when left as it was.
/// </summary>
public sealed record SpaceSettingsEdit(string? Language, string? RetentionDays) : TeamFolderEdit
{
    public override TeamFolderRevision RevisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId) =>
        revise.SpaceSettings(teamSpaceId, Language, RetentionDays);
}
