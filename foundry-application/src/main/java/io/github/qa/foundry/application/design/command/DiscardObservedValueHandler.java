package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.query.DictionaryProposalList.ProposedValue;
import io.github.qa.foundry.application.design.query.ListDictionaryProposalsHandler;
import io.github.qa.foundry.application.teamcontext.api.DiscardTeamValue;
import io.github.qa.foundry.application.teamcontext.api.DiscardTeamValueHandler;
import io.github.qa.foundry.domain.design.ObservedValueNotFound;

/**
 * Handles {@link DiscardObservedValue} (E4.7): only a value the team space's
 * traffic proposes is discarded, through Team context's
 * {@code DiscardTeamValue} ({@code LearnedValueDiscarded}, beside the discards
 * of the team memory), after which it is never proposed again; any other,
 * another team space's included, is refused with {@link ObservedValueNotFound}
 * and nothing is journaled (§11 Isolation).
 */
public final class DiscardObservedValueHandler {
   private final ListDictionaryProposalsHandler proposals;
   private final DiscardTeamValueHandler discard;

   public DiscardObservedValueHandler(ListDictionaryProposalsHandler proposals, DiscardTeamValueHandler discard) {
      this.proposals = proposals;
      this.discard = discard;
   }

   public void handle(DiscardObservedValue command) {
      ProposedValue proposed = proposals.proposed(command.teamSpaceId(), command.field(), command.value());
      discard.handle(new DiscardTeamValue(command.teamSpaceId(), proposed.field(), proposed.value(), command.author()));
   }
}
