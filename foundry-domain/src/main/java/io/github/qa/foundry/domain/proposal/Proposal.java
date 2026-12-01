package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.stream.Stream;

/**
 * Aggregate root of Proposal and decision (E1.5): the files a person decides
 * on, item by item, before anything leaves Foundry.
 */
public final class Proposal {
   private final ProposalId id;
   private final TeamSpaceId teamSpaceId;
   private final ProposedContent content;
   private final ReviewItems items;

   private Proposal(ProposalId id, TeamSpaceId teamSpaceId, ProposedContent content, ReviewItems items) {
      this.id = id;
      this.teamSpaceId = teamSpaceId;
      this.content = content;
      this.items = items;
   }

   /**
    * Creates a proposal from a submission: every item, keyed and with its
    * provenance, awaits a decision.
    */
   public static Proposal submit(ProposalId id, TeamSpaceId teamSpaceId, ProposedContent content,
         List<ReviewItem> items) {
      return new Proposal(id, teamSpaceId, content, new ReviewItems(items));
   }

   public ProposalId id() {
      return id;
   }

   public TeamSpaceId teamSpaceId() {
      return teamSpaceId;
   }

   public ProposedContent content() {
      return content;
   }

   public Stream<ReviewItem> items() {
      return items.stream();
   }

   /** How many items still await a decision. */
   public int pendingCount() {
      return items.pendingCount();
   }

   public boolean isApproved() {
      return false;
   }
}
