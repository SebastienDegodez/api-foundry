package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ProposalDescription;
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
 * and the text a person wrote, if any (E1.10). It counts and lists only what is
 * delivered: a rejected item is left out (E1.13).
 */
final class PullRequestDescriptionBuilder implements ProposalDescription {
   private final Map<Severity, List<ReviewItemKey>> changes = new EnumMap<>(Severity.class);
   private final Set<ReviewItemKey> delivered = new HashSet<>();
   private ProposedContent content;
   private Optional<PullRequestText> edited = Optional.empty();

   @Override
   public void content(ProposedContent proposedContent) {
      content = proposedContent;
   }

   /**
    * A rejected item is not delivered: its examples never leave Foundry (E1.13).
    */
   @Override
   public void item(ReviewItemKey key, Provenance provenance, Decision decision) {
      if (decision != Decision.REJECTED) {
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
      edited = Optional.of(text);
   }

   PullRequestDescription build(Language language) {
      return new PullRequestDescription(language, content.subject(),
            content.files().stream().map(ProposedFile::path).toList(), delivered.size(),
            Arrays.stream(Severity.values()).filter(changes::containsKey)
                  .map(severity -> new PullRequestDescription.SeverityGroup(severity, changes.get(severity))).toList(),
            edited);
   }
}
