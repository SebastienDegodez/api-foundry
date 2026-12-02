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
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * Listens to what a proposal tells about itself and builds the description of
 * its pull request: its changes grouped by severity, breaking first (E1.20),
 * and the text a person wrote, if any (E1.10).
 */
final class PullRequestDescriptionBuilder implements ProposalDescription {
   private final Map<Severity, List<ReviewItemKey>> changes = new EnumMap<>(Severity.class);
   private ProposedContent content;
   private int itemCount;
   private Optional<PullRequestText> edited = Optional.empty();

   @Override
   public void content(ProposedContent proposedContent) {
      content = proposedContent;
   }

   @Override
   public void item(ReviewItemKey key, Provenance provenance, Decision decision) {
      itemCount++;
   }

   @Override
   public void change(ReviewItemKey key, Severity severity) {
      changes.computeIfAbsent(severity, none -> new ArrayList<>()).add(key);
   }

   @Override
   public void pullRequestText(PullRequestText text) {
      edited = Optional.of(text);
   }

   PullRequestDescription build(Language language) {
      return new PullRequestDescription(language, content.subject(),
            content.files().stream().map(ProposedFile::path).toList(), itemCount,
            Arrays.stream(Severity.values()).filter(changes::containsKey)
                  .map(severity -> new PullRequestDescription.SeverityGroup(severity, changes.get(severity))).toList(),
            edited);
   }
}
