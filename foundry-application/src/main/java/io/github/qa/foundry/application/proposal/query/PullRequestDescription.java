package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.shared.Language;
import java.util.List;

/**
 * Read model of a pull request description (event model, slice P6): the team
 * space's language, the subject, the repository paths of the proposed files and
 * the number of review items. It holds no text: the entry point writes it with
 * the message file of that language.
 */
public record PullRequestDescription(Language language, ProposalSubject subject, List<String> filePaths,
      int itemCount) {
}
