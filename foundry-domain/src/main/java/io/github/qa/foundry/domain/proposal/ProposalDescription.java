package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * What a proposal tells about itself to whoever reads it (a read model, a
 * test): the proposal answers through these calls instead of exposing its
 * state. Every call is optional to listen to.
 */
public interface ProposalDescription {
   default void identifiedBy(ProposalId id) {
   }

   default void content(ProposedContent content) {
   }

   /**
    * The contract the proposal is designed from, told only when its producer gave
    * it (E1.10); the coverage reads its operations (E5.2).
    */
   default void contract(SourceContract contract) {
   }

   default void item(ReviewItemKey key, Provenance provenance, Decision decision) {
   }

   /** What the producer reports about the proposal as a whole (story #55). */
   default void notes(List<ProposalNote> notes) {
   }

   default void pending(int count) {
   }

   default void approved(boolean approved) {
   }

   default void notice(Notice notice) {
   }

   /** The severity of an item's change, told right after the item (E1.20). */
   default void change(ReviewItemKey key, Severity severity) {
   }

   /** The pull request description as a person edited it (E1.10). */
   default void pullRequestText(PullRequestText text) {
   }

   /** The pull request text frozen at approval, edited or generated (P-I6). */
   default void approvedPullRequestText(PullRequestText text) {
   }
}
