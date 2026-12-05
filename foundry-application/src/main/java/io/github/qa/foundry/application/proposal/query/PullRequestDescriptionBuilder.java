package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ProposalDescription;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.shared.Language;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.EnumMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;

/**
 * Listens to what a proposal tells about itself and builds the description of
 * its pull request: its changes grouped by severity, breaking first (E1.20),
 * and the text a person wrote or the approval froze, if any (E1.10). It counts
 * and lists only what is delivered: a rejected item is left out (E1.13).
 */
final class PullRequestDescriptionBuilder implements ProposalDescription {
   private final Map<Severity, List<ReviewItemKey>> changes = new EnumMap<>(Severity.class);
   private final Set<ReviewItemKey> delivered = new HashSet<>();
   private ProposalId proposalId;
   private ProposedContent content;
   private Optional<PullRequestText> fixed = Optional.empty();

   @Override
   public void identifiedBy(ProposalId id) {
      proposalId = id;
   }

   @Override
   public void content(ProposedContent proposedContent) {
      content = proposedContent;
   }

   /**
    * A rejected or withdrawn item is not delivered: its examples never leave
    * Foundry (E1.13, E4.3).
    */
   @Override
   public void item(ReviewItemKey key, Provenance provenance, Decision decision) {
      if (decision.leaves()) {
         delivered.add(key);
      }
   }

   @Override
   public void change(ReviewItemKey key, Severity severity) {
      if (delivered.contains(key)) {
         changes.computeIfAbsent(severity, none -> new ArrayList<>()).add(key);
      }
   }

   @Override
   public void pullRequestText(PullRequestText text) {
      fixed = Optional.of(text);
   }

   @Override
   public void approvedPullRequestText(PullRequestText text) {
      fixed = Optional.of(text);
   }

   /** The text Foundry writes from the content, whatever a person edited. */
   PullRequestText generated(Language language, PullRequestMarkdown markdown) {
      return markdown.write(proposalId, described(), language);
   }

   PullRequestDescription build(Language language, PullRequestMarkdown markdown) {
      return new PullRequestDescription(language, described(), fixed.orElseGet(() -> generated(language, markdown)),
            fixed.isPresent());
   }

   private PullRequestDescription.Content described() {
      return new PullRequestDescription.Content(content.subject(),
            content.files().stream().map(ProposedFile::path).toList(), delivered.size(),
            Arrays.stream(Severity.values()).filter(changes::containsKey)
                  .map(severity -> new PullRequestDescription.SeverityGroup(severity, changes.get(severity))).toList());
   }
}
