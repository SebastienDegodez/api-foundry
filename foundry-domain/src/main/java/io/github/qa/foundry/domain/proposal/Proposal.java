package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Optional;

/**
 * Aggregate root of Proposal and decision (E1.5): the files a person decides
 * on, item by item, before anything leaves Foundry.
 */
public final class Proposal {
   private final ProposalIdentity identity;
   private final ReviewedContent reviewed;

   private Proposal(ProposalIdentity identity, ReviewedContent reviewed) {
      this.identity = identity;
      this.reviewed = reviewed;
   }

   /**
    * Creates a proposal from a submission: every item, keyed and with its
    * provenance, awaits a decision.
    */
   public static Proposal submit(ProposalId id, TeamSpaceId teamSpaceId, ProposedContent content,
         List<ReviewItem> items) {
      return submit(id, teamSpaceId, content, items, List.of());
   }

   /**
    * Creates a proposal from a submission with the notices of its producer, shown
    * to the reviewer (E1.2).
    */
   public static Proposal submit(ProposalId id, TeamSpaceId teamSpaceId, ProposedContent content,
         List<ReviewItem> items, List<Notice> notices) {
      return submit(id, teamSpaceId, content, items, notices, List.of());
   }

   /**
    * Creates a proposal from a submission whose producer also reports these notes
    * about the proposal as a whole (story #55).
    */
   public static Proposal submit(ProposalId id, TeamSpaceId teamSpaceId, ProposedContent content,
         List<ReviewItem> items, List<Notice> notices, List<ProposalNote> notes) {
      return submit(id, teamSpaceId, new DeliveryCandidate(content, Optional.empty()), items, notices, notes);
   }

   /**
    * Creates a proposal from a submission that gives the contract its content is
    * designed from, for the checks of E1.10.
    */
   public static Proposal submit(ProposalId id, TeamSpaceId teamSpaceId, DeliveryCandidate candidate,
         List<ReviewItem> items, List<Notice> notices, List<ProposalNote> notes) {
      return new Proposal(new ProposalIdentity(id, teamSpaceId),
            new ReviewedContent(new ReviewMaterial(new ReviewItems(items),
                  new ProducerReports(new ProposalNotes(notes), new Notices(notices))), new Approval(candidate)));
   }

   /**
    * Whether this is the proposal of that identifier in that team space (P-I4).
    */
   public boolean isIdentifiedBy(ProposalId id, TeamSpaceId teamSpaceId) {
      return identity.equals(new ProposalIdentity(id, teamSpaceId));
   }

   /** Whether both are the same proposal, whatever their decisions. */
   public boolean sharesIdentityWith(Proposal other) {
      return identity.equals(other.identity);
   }

   /** How many items still await a decision. */
   public int pendingCount() {
      return reviewed.pendingCount();
   }

   /**
    * A person decides on one item: accepts or rejects it, with who decided, why
    * and when (E1.5, E1.13). Refused for an item the proposal does not hold
    * (P-I3), and once the proposal is approved (P-I2).
    *
    * @return the decision, as the journal keeps it (PRD §11 Audit)
    */
   public ProposalItemDecided decide(ReviewItemKey key, Ruling ruling) {
      reviewed.decide(key, ruling.verdict().decision());
      return new ProposalItemDecided(new DecidedItem(identity.id(), key), ruling);
   }

   /**
    * A person approves the whole proposal: refused while an item awaits a decision
    * (P-I1), then while a check of what it delivers failed (P-I5); freezes the
    * approved snapshot (P-I2) without the examples of the rejected items, which
    * never leave Foundry (E1.13).
    */
   public void approve(RejectionFilter filter, CheckReport report) {
      reviewed.approve(filter, report);
   }

   /**
    * What would leave Foundry, without the examples of the rejected items: what
    * the checks of E1.10 read and the preview shows.
    */
   public DeliveryCandidate deliveryCandidate(RejectionFilter filter) {
      return reviewed.deliveryCandidate(filter);
   }

   /**
    * A person rewrites the title and body of the pull request before approval
    * (E1.10, P-I6).
    */
   public void editPullRequestDescription(PullRequestText text) {
      reviewed.editPullRequestDescription(text);
   }

   /** The approved snapshot, the only source of a download (P-I2). */
   public ApprovedSnapshot approvedSnapshot() {
      return reviewed.approvedSnapshot();
   }

   /**
    * The delivery that followed the decisions: the examples archive, once the
    * proposal is approved (E1.13).
    */
   public Optional<ArchiveName> delivery() {
      return reviewed.delivery();
   }

   /** Tells the proposal's identifier, content, notes, items and decisions. */
   public void describeTo(ProposalDescription description) {
      description.identifiedBy(identity.id());
      reviewed.describeTo(description);
   }
}
