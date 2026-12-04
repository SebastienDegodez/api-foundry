package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.MicrocksService;
import io.github.qa.foundry.application.design.port.MicrocksServices;
import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * Handles {@link ProposeMicrocksTest} (E2.10, principles 5 and 7): the
 * operation must diverge in an API the team space sees now
 * ({@link DivergenceNotFound} otherwise, §11 Isolation), and Microcks must hold
 * the service of that API ({@link MicrocksServiceNotFound} otherwise). Foundry
 * proposes the test and the address of Microcks' test launcher for that
 * service; it never runs it, and the contract is left as it is.
 */
public final class ProposeMicrocksTestHandler {
   private final ListFieldDivergencesHandler divergences;
   private final MicrocksServices services;

   public ProposeMicrocksTestHandler(ListFieldDivergencesHandler divergences, MicrocksServices services) {
      this.divergences = divergences;
      this.services = services;
   }

   public MicrocksTestProposal handle(ProposeMicrocksTest query) {
      ApiIdentity api = query.api();
      String operation = query.operation().value();
      boolean diverges = divergences.handle(new ListFieldDivergences(query.teamSpaceId())).apis().stream().filter(
            listed -> listed.apiName().equals(api.name().value()) && listed.apiVersion().equals(api.version().value()))
            .flatMap(listed -> listed.operations().stream()).anyMatch(listed -> listed.operation().equals(operation));
      if (!diverges) {
         throw new DivergenceNotFound(operation);
      }
      MicrocksService service = services.serviceOf(api)
            .orElseThrow(() -> new MicrocksServiceNotFound(api.displayName()));
      return new MicrocksTestProposal(api.name().value(), api.version().value(), operation, service.identifier(),
            service.testLauncher().toString(), false);
   }
}
