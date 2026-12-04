package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.MicrocksServices;

/** Handles {@link ProposeMicrocksTest} (E2.10). Not delivered yet. */
public final class ProposeMicrocksTestHandler {
   public ProposeMicrocksTestHandler(ListFieldDivergencesHandler divergences, MicrocksServices services) {
   }

   public MicrocksTestProposal handle(ProposeMicrocksTest query) {
      return new MicrocksTestProposal(query.api().name().value(), query.api().version().value(),
            query.operation().value(), "", "", false);
   }
}
