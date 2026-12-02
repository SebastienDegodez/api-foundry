package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Severity;
import java.util.List;
import java.util.Optional;

/**
 * Read model of a pull request description (event model, slice P6): the team
 * space's language, the subject, the repository paths of the proposed files and
 * the number of review items. It holds no text: the entry point writes it with
 * the message file of that language.
 */
public record PullRequestDescription(Language language, ProposalSubject subject, List<String> filePaths, int itemCount,
      List<SeverityGroup> groups, Optional<PullRequestText> edited) {

   /**
    * The changes of one severity, in proposal order (E1.20); breaking changes each
    * get a link to their review from the entry point.
    */
   public record SeverityGroup(Severity severity, List<ReviewItemKey> changes) {
   }
}
