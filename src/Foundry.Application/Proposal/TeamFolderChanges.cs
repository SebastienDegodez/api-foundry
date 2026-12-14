using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Prepares the pull request of a team folder change (E5.3): Team context revises the edit, refusing one a generation could
/// not read; the revised file gives its branch and its line differences, and the title and body are written in the team
/// space's pull request language. A change holding a secret, in its file or its text, is refused with
/// <c>DeliveryBlocked</c> (E1.10); only a dictionary a person edited, the team's own test data, has a credential flagged
/// instead (the edit chooses its check): the change carries the flags and its body warns the reviewers. A value observed in
/// traffic or learned is never relaxed. Nothing is written. The use cases pass their own ports.
/// </summary>
internal static class TeamFolderChanges
{
    /// <summary>The revised file of this edit, its differences and its pull request text.</summary>
    public static PreparedChange Prepare(ITeamFolderRevisionSources sources, IPullRequestLanguagesGateway languages,
        ITeamFolderWording wording, TeamSpaceId teamSpaceId, TeamFolderEdit edit, Reviewer author)
    {
        var revision = edit.RevisedBy(sources, teamSpaceId);
        var file = new RevisedFile(new DocumentPath(revision.Path), new FileRevision(revision.Current, revision.Revised));
        var differences = file.Revision.Differences();
        var language = languages.Of(teamSpaceId);
        var plain = new PullRequestText(wording.Title(language, revision.Path),
            wording.Body(language, author.Name, differences.Added(), differences.Removed()));
        var flags = edit.SecretCheck(file, plain).Findings
            .Select(finding => new CheckIssue(finding.Reason.Code(), finding.Path(), finding.Detail())).ToValueList();
        return new PreparedChange(file, differences, Warned(wording, language, plain, flags), flags);
    }

    /// <summary>The pull request text, its body ending with one warning per flag.</summary>
    private static PullRequestText Warned(ITeamFolderWording wording, Language language, PullRequestText plain, ValueList<CheckIssue> flags)
    {
        if (flags.Count == 0)
        {
            return plain;
        }

        var warnings = new List<string>();
        foreach (CheckIssue flag in flags)
        {
            warnings.Add(wording.Flagged(language, flag.Path, flag.Detail));
        }

        return new PullRequestText(plain.Title.Value, plain.Body.Value + "\n\n" + string.Join("\n", warnings));
    }

    /// <summary>A team folder change ready for its pull request, with the flags of its no-secret check.</summary>
    public sealed record PreparedChange(RevisedFile File, LineDifferences Differences, PullRequestText Description, ValueList<CheckIssue> Flags);
}
