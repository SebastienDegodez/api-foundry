package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ProposalDescription;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.Language;
import java.util.List;
import java.util.Optional;

/**
 * Listens to what a proposal tells about itself and builds the description of
 * its pull request.
 */
final class PullRequestDescriptionBuilder implements ProposalDescription {
   private ProposedContent content;
   private int itemCount;

   @Override
   public void content(ProposedContent proposedContent) {
      content = proposedContent;
   }

   @Override
   public void item(ReviewItemKey key, Provenance provenance, Decision decision) {
      itemCount++;
   }

   PullRequestDescription build(Language language) {
      return new PullRequestDescription(language, content.subject(),
            content.files().stream().map(ProposedFile::path).toList(), itemCount, List.of(), Optional.empty());
   }
}
