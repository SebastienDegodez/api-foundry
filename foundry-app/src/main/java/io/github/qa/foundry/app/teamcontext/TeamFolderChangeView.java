package io.github.qa.foundry.app.teamcontext;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.api.CheckIssue;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.DiffLine;
import io.github.qa.foundry.application.proposal.query.TeamFolderChangePreview;
import io.github.qa.foundry.domain.shared.Language;
import java.util.List;

/**
 * The pull request a team folder change would open, as JSON (E5.3): its file,
 * branch, lines and diff, its title and body in the team space's language, and
 * the flags of its no-secret check in the request's language (E1.10): a
 * credential a team dictionary holds, which does not stop the change.
 */
public record TeamFolderChangeView(String path, String branch, int addedLines, int removedLines, List<DiffLine> diff,
      String title, String body, List<FlagView> flags) {

   /** A flag: its reason, its file, its detail and its message. */
   public record FlagView(String reason, String path, String detail, String message) {
   }

   static TeamFolderChangeView of(TeamFolderChangePreview preview, Language language) {
      return new TeamFolderChangeView(preview.path(), preview.branch(), preview.addedLines(), preview.removedLines(),
            preview.diff(), preview.title(), preview.body(),
            preview.flags().stream().map(flag -> flag(flag, language)).toList());
   }

   private static FlagView flag(CheckIssue flag, Language language) {
      return new FlagView(flag.reason(), flag.path(), flag.detail(),
            Messages.text(language, "teamFolder.flag." + flag.reason(), flag.path(), flag.detail()));
   }
}
