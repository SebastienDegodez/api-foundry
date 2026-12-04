package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.query.ApiTrafficCandidates;
import io.github.qa.foundry.application.design.query.TrafficCandidates;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.domain.design.ApiSlug;
import io.github.qa.foundry.domain.design.ExamplesFileName;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Optional;

/**
 * Handles {@link ProposeTrafficExamples}: the candidate examples of the API,
 * one per class of the exchanges that match one of its operations, each review
 * item with the calls it stands for (E2.16), written as its APIExamples file
 * (method, path values, query, bodies and status: no header, trace or span of
 * the raw traffic, §11 Données) and submitted as a proposal, one review item
 * per candidate attached to its operation, a candidate without response body
 * noted {@code IncompleteExchange} (E2.3, E1.5). Refused with
 * {@link TrafficCandidatesNotFound} when no exchange matches the API, and with
 * {@code ApiOwnedByAnotherTeam} for an API of another team: only its own team,
 * or any team for a common API, proposes its examples (API ownership rule).
 */
public final class ProposeTrafficExamplesHandler {
   private final TrafficCandidates candidates;
   private final ApiExamplesWriter apiExamplesWriter;
   private final SubmitProposalHandler submitProposal;

   private final RetrieveGenerationSettingsHandler retrieveSettings;
   private final DrawSource draws;

   public ProposeTrafficExamplesHandler(TrafficCandidates candidates, ApiExamplesWriter apiExamplesWriter,
         SubmitProposalHandler submitProposal, RetrieveGenerationSettingsHandler retrieveSettings, DrawSource draws) {
      this.candidates = candidates;
      this.apiExamplesWriter = apiExamplesWriter;
      this.submitProposal = submitProposal;
      this.retrieveSettings = retrieveSettings;
      this.draws = draws;
   }

   public void handle(ProposeTrafficExamples command) {
      ApiTrafficCandidates api = candidates.of(command.teamSpaceId()).apis().stream()
            .filter(candidates -> candidates.api().equals(command.api())).findFirst()
            .orElseThrow(() -> new TrafficCandidatesNotFound(command.api()));
      api.owner().requireChangeBy(command.teamSpaceId(), api.api());
      ApiIdentity identity = api.api();
      ApiSlug slug = ApiSlug.of(identity);
      SubmittedFile file = new SubmittedFile(new ExamplesFileName(slug).path(),
            apiExamplesWriter.write(identity, api.examples()));
      submitProposal.handle(new SubmitProposal(command.proposalId(), command.teamSpaceId(), identity.name().value(),
            identity.version().value(), slug.value(), List.of(file),
            api.cases().stream().map(found -> ExampleDrafts.draft(found.candidate()).observing(found.calls().value()))
                  .toList(),
            List.of(), List.of(), List.of(),
            Optional.of(new SubmittedFile(api.contract().name(), api.contract().content()))));
   }
}
