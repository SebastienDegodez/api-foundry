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
}
