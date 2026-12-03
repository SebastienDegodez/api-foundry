package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.query.ApiTrafficCandidates;
import io.github.qa.foundry.application.design.query.TrafficCandidates;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.domain.design.ApiSlug;
import io.github.qa.foundry.domain.design.ExamplesFileName;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Optional;

/**
 * Handles {@link ProposeTrafficExamples}: the candidate examples of the API,
 * one per exchange that matches one of its operations, written as its
 * APIExamples file (method, path values, query, bodies and status: no header,
 * trace or span of the raw traffic, §11 Données) and submitted as a proposal,
 * one review item per candidate attached to its operation, a candidate without
 * response body noted {@code IncompleteExchange} (E2.3, E1.5). Refused with
 * {@link TrafficCandidatesNotFound} when no exchange matches the API, and with
 * {@link TrafficApiOwnerUnknown} for an API no repository bound to the team
 * space holds: Foundry cannot tell yet whether another team owns it.
 */
public final class ProposeTrafficExamplesHandler {
   private final TrafficCandidates candidates;
   private final ApiExamplesWriter apiExamplesWriter;
   private final SubmitProposalHandler submitProposal;

   public ProposeTrafficExamplesHandler(TrafficCandidates candidates, ApiExamplesWriter apiExamplesWriter,
         SubmitProposalHandler submitProposal) {
      this.candidates = candidates;
      this.apiExamplesWriter = apiExamplesWriter;
      this.submitProposal = submitProposal;
   }

   public void handle(ProposeTrafficExamples command) {
      ApiTrafficCandidates api = candidates.of(command.teamSpaceId()).apis().stream()
            .filter(candidates -> candidates.api().equals(command.api())).findFirst()
            .orElseThrow(() -> new TrafficCandidatesNotFound(command.api()));
      if (!api.owned()) {
         throw new TrafficApiOwnerUnknown(api.api());
      }
      ApiIdentity identity = api.api();
      ApiSlug slug = ApiSlug.of(identity);
      SubmittedFile file = new SubmittedFile(new ExamplesFileName(slug).path(),
            apiExamplesWriter.write(identity, api.examples()));
      submitProposal.handle(new SubmitProposal(command.proposalId(), command.teamSpaceId(), identity.name().value(),
            identity.version().value(), slug.value(), List.of(file),
            api.examples().stream().map(ExampleDrafts::draft).toList(), List.of(), List.of(), List.of(),
            Optional.of(new SubmittedFile(api.contract().name(), api.contract().content()))));
   }
}
