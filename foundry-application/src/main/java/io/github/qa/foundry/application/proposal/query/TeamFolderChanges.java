package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.api.CheckIssue;
import io.github.qa.foundry.application.proposal.command.TeamFolderEdit;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.domain.proposal.DocumentPath;
import io.github.qa.foundry.domain.proposal.FileRevision;
import io.github.qa.foundry.domain.proposal.LineDifferences;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.RevisedFile;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.stream.Collectors;

/**
 * Prepares the pull request of a team folder change (E5.3): Team context
 * revises the edit, refusing one a generation could not read; the revised file
 * gives its branch and its line differences, and the title and body are written
 * in the team space's pull request language. A change holding a secret, in its
 * file or its text, is refused with {@code DeliveryBlocked} (E1.10); only a
 * dictionary a person edited, the team's own test data, has a credential
 * flagged instead (the edit chooses its check): the change carries the flags
 * and its body warns the reviewers. A value observed in traffic or learned is
 * never relaxed. Nothing is written.
 */
public final class TeamFolderChanges {
   private final ReviseTeamFolder revise;
   private final PullRequestLanguages languages;
   private final TeamFolderWording wording;

   public TeamFolderChanges(ReviseTeamFolder revise, PullRequestLanguages languages, TeamFolderWording wording) {
      this.revise = revise;
      this.languages = languages;
      this.wording = wording;
   }

   /** The revised file of this edit, its differences and its pull request text. */
   public PreparedChange prepare(TeamSpaceId teamSpaceId, TeamFolderEdit edit, Reviewer author) {
      TeamFolderRevision revision = edit.revisedBy(revise, teamSpaceId);
      RevisedFile file = new RevisedFile(new DocumentPath(revision.path()),
            new FileRevision(revision.current(), revision.revised()));
      LineDifferences differences = file.revision().differences();
      Language language = languages.of(teamSpaceId);
      PullRequestText plain = new PullRequestText(wording.title(language, revision.path()),
            wording.body(language, author.name(), differences.added(), differences.removed()));
      List<CheckIssue> flags = edit.secretCheck(file, plain).findings().stream()
            .map(finding -> new CheckIssue(finding.reason().code(), finding.path(), finding.detail())).toList();
      return new PreparedChange(file, differences, warned(plain, flags, language), flags);
   }

   /** The pull request text, its body ending with one warning per flag. */
   private PullRequestText warned(PullRequestText plain, List<CheckIssue> flags, Language language) {
      if (flags.isEmpty()) {
         return plain;
      }
      String warnings = flags.stream().map(flag -> wording.flagged(language, flag.path(), flag.detail()))
            .collect(Collectors.joining("\n"));
      return new PullRequestText(plain.title().value(), plain.body().value() + "\n\n" + warnings);
   }

   /**
    * A team folder change ready for its pull request, with the flags of its
    * no-secret check.
    */
   public record PreparedChange(RevisedFile file, LineDifferences differences, PullRequestText description,
         List<CheckIssue> flags) {
      public PreparedChange {
         flags = List.copyOf(flags);
      }
   }
}
