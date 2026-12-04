package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.Notice;
import io.github.qa.foundry.domain.proposal.ProposalDescription;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNote;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.application.proposal.port.AcceptanceSetting;
import io.github.qa.foundry.application.proposal.port.ReviewThreshold;
import java.util.ArrayList;
import java.util.List;

/** Listens to what a proposal tells about itself and builds its review. */
final class ProposalReviewBuilder implements ProposalDescription {
   private final AcceptanceSetting acceptance;
   private final List<ProposalReview.Item> items = new ArrayList<>();
   private final List<ProposalReview.Notice> notices = new ArrayList<>();
   private List<ProposalNote> notes = List.of();
   private ProposalId proposalId;
   private ProposedContent content;
   private int pendingCount;
   private boolean approved;

   /** A builder that holds each item's score against that threshold (E4.3). */
   ProposalReviewBuilder(ReviewThreshold threshold) {
      this(new AcceptanceSetting(false, threshold));
   }

   /**
    * A builder that also tells whether the team space allows automatic acceptance
    * (E4.3).
    */
   ProposalReviewBuilder(AcceptanceSetting acceptance) {
      this.acceptance = acceptance;
   }

   @Override
   public void identifiedBy(ProposalId id) {
      proposalId = id;
   }

   @Override
   public void content(ProposedContent proposedContent) {
      content = proposedContent;
   }

   @Override
   public void item(ReviewItemKey key, Provenance provenance, Decision decision) {
      items.add(new ProposalReview.Item(key, provenance.technique(), provenance.algorithm(), decision,
            provenance.values(), provenance.notes(), provenance.scenario(), provenance.representedCalls(),
            provenance.confidence(), provenance.confidence().isBelow(acceptance.threshold().value())));
   }

   @Override
   public void notice(Notice notice) {
      notices.add(new ProposalReview.Notice(notice.operation(), notice.reason()));
   }

   @Override
   public void notes(List<ProposalNote> proposalNotes) {
      notes = proposalNotes;
   }

   @Override
   public void pending(int count) {
      pendingCount = count;
   }

   @Override
   public void approved(boolean isApproved) {
      approved = isApproved;
   }

   ProposalReview build() {
      return new ProposalReview(proposalId, content.subject(), content.files().stream().toList(), items,
            content.report().gaps(), pendingCount, approved, notices, notes, acceptance.threshold().value(),
            !acceptance.threshold().valid(), acceptance.allowed());
   }
}
