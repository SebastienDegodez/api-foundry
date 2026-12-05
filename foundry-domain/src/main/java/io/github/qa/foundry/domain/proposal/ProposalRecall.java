package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * Rebuilds a proposal from what a store kept of its {@link ProposalRecording}
 * (EP-008-S06): the same identity, delivery, text, approval, items with their
 * decisions, notes and notices. Told the calls in the recording's order, it
 * gives the proposal; one that misses its identity or its delivery is refused.
 */
public final class ProposalRecall implements ProposalRecording {
   private Optional<ProposalIdentity> identity = Optional.empty();
   private final RecalledContent content = new RecalledContent();

   @Override
   public void identity(ProposalId id, TeamSpaceId teamSpaceId) {
      identity = Optional.of(new ProposalIdentity(id, teamSpaceId));
   }

   @Override
   public void delivery(ProposedDelivery proposed) {
      content.approval.delivery(proposed);
   }

   @Override
   public void edited(PullRequestText text) {
      content.approval.edited(text);
   }

   @Override
   public void approved(DeliveryContent approved) {
      content.approval.approved(approved);
   }

   @Override
   public void item(ReviewItemKey key, Provenance provenance, Severity severity, Decision decision) {
      content.material.item(ReviewItem.recalled(key, new ProposedChange(provenance, severity), decision));
   }

   @Override
   public void notes(List<ProposalNote> notes) {
      content.material.reports.notes = notes;
   }

   @Override
   public void notices(List<Notice> notices) {
      content.material.reports.notices = notices;
   }

   /** The proposal rebuilt; refused while its identity or delivery is missing. */
   public Proposal proposal() {
      return Proposal.recalled(identity.orElseThrow(() -> new IllegalStateException("A proposal needs its identity")),
            content.reviewed());
   }

   /** The approval and the material recalled so far. */
   private static final class RecalledContent {
      private final RecalledApproval approval = new RecalledApproval();
      private final RecalledMaterial material = new RecalledMaterial();

      ReviewedContent reviewed() {
         return new ReviewedContent(material.material(), approval.approval());
      }
   }

   /** The draft and, once approved, the snapshot. */
   private static final class RecalledApproval {
      private Optional<DeliveryDraft> draft = Optional.empty();
      private Optional<ApprovedSnapshot> snapshot = Optional.empty();

      void delivery(ProposedDelivery proposed) {
         draft = Optional.of(new DeliveryDraft(proposed, Optional.empty()));
      }

      void edited(PullRequestText text) {
         draft = Optional.of(draft().describedAs(text));
      }

      void approved(DeliveryContent approved) {
         snapshot = Optional.of(new ApprovedSnapshot(approved));
      }

      Approval approval() {
         return Approval.recalled(draft(), snapshot);
      }

      private DeliveryDraft draft() {
         return draft.orElseThrow(() -> new IllegalStateException("A proposal needs its delivery"));
      }
   }

   /** The items, in their order, and the producer's reports. */
   private static final class RecalledMaterial {
      private final List<ReviewItem> items = new ArrayList<>();
      private final RecalledReports reports = new RecalledReports();

      void item(ReviewItem item) {
         items.add(item);
      }

      ReviewMaterial material() {
         return new ReviewMaterial(new ReviewItems(items),
               new ProducerReports(new ProposalNotes(reports.notes), new Notices(reports.notices)));
      }
   }

   /** The producer's notes and notices. */
   private static final class RecalledReports {
      private List<ProposalNote> notes = List.of();
      private List<Notice> notices = List.of();
   }
}
