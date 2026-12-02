package io.github.qa.foundry.domain.proposal;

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

   default void item(ReviewItemKey key, Provenance provenance, Decision decision) {
   }

   default void pending(int count) {
   }

   default void approved(boolean approved) {
   }

   default void notice(Notice notice) {
   }
}
