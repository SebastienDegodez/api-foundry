package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ProposalDescription;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Severity;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * Listens to what a proposal tells about itself and builds the preview of its
 * delivery. Foundry does not read the target repository yet: every proposed
 * file is new, so its diff is all additions.
 */
final class DeliveryPreviewBuilder implements ProposalDescription {
   private final List<DeliveryPreview.Change> changes = new ArrayList<>();
   private ProposalId proposalId;
   private ProposedContent content;
   private final Map<ReviewItemKey, Provenance> provenances = new HashMap<>();
   private boolean approved;

   @Override
   public void identifiedBy(ProposalId id) {
      proposalId = id;
   }

   @Override
   public void content(ProposedContent proposedContent) {
      content = proposedContent;
   }

   /**
    * A rejected or withdrawn item changes nothing: its examples never leave
    * Foundry (E1.13, E4.3).
    */
   @Override
   public void item(ReviewItemKey key, Provenance provenance, Decision decision) {
      if (decision.leaves()) {
         provenances.put(key, provenance);
      }
   }

   /**
    * The change of an item: the item's provenance gives its reason and algorithm.
    */
   @Override
   public void change(ReviewItemKey key, Severity severity) {
      Optional.ofNullable(provenances.get(key)).ifPresent(provenance -> changes
            .add(new DeliveryPreview.Change(key, provenance.technique(), provenance.algorithm(), severity)));
   }

   @Override
   public void approved(boolean isApproved) {
      approved = isApproved;
   }

   /**
    * The preview of the files that would leave, with the verdict of their checks.
    */
   DeliveryPreview build(ProposedFiles delivered, DeliveryVerdict checks) {
      return new DeliveryPreview(proposalId, content.subject(),
            delivered.stream().map(DeliveryPreviewBuilder::newFile).toList(), changes, checks, approved);
   }

   private static DeliveryPreview.FilePreview newFile(ProposedFile file) {
      List<DeliveryPreview.DiffLine> diff = file.content().lines()
            .map(line -> new DeliveryPreview.DiffLine(DeliveryPreview.LineKind.ADDED, line)).toList();
      return new DeliveryPreview.FilePreview(file.path(), diff.size(), 0, diff);
   }
}
