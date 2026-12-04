package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.query.ApiTrafficCandidates;
import io.github.qa.foundry.application.design.query.TrafficCandidates;
import io.github.qa.foundry.application.proposal.api.ProposalNoteDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettings;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.domain.design.ObservedCases;
import io.github.qa.foundry.domain.design.ValueLanguage;
import io.github.qa.foundry.domain.design.ValueResolution;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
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
 * noted {@code IncompleteExchange} (E2.3, E1.5). A response field that changed
 * at every call of its class is a Microcks expression (E2.14); a body value the
 * sender masked takes the value the resolution of PRD §9 gives it, the team
 * space's generation settings asked for only then, or is noted
 * {@code MaskedValueToComplete} (E2.15): without seed in the team space, every
 * masked value is kept so, and the proposal noted
 * {@code MaskedValuesWithoutSeed}. Refused with
 * {@link TrafficCandidatesNotFound} when no exchange matches the API, and with
 * {@code ApiOwnedByAnotherTeam} for an API of another team: only its own team,
 * or any team for a common API, proposes its examples (API ownership rule).
 */
public final class ProposeTrafficExamplesHandler {
   private static final String MASKED_VALUES_WITHOUT_SEED = "MaskedValuesWithoutSeed";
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
      ObservedCases observed = api.cases();
      Optional<ValueResolution> resolution = observed.holdsMaskedValue()
            ? resolution(command.teamSpaceId())
            : Optional.empty();
      ObservedCases cases = observed.unmasked(resolution);
      List<ProposalNoteDraft> notes = observed.holdsMaskedValue() && resolution.isEmpty()
            ? List.of(new ProposalNoteDraft(MASKED_VALUES_WITHOUT_SEED, List.of()))
            : List.of();
      ApiIdentity identity = api.api();
      ApiSlug slug = ApiSlug.of(identity);
      SubmittedFile file = new SubmittedFile(new ExamplesFileName(slug).path(),
            apiExamplesWriter.write(identity, cases.candidates()));
      submitProposal.handle(new SubmitProposal(command.proposalId(), command.teamSpaceId(), identity.name().value(),
            identity.version().value(), slug.value(), List.of(file),
            cases.stream().map(found -> ExampleDrafts.draft(found.candidate()).observing(found.calls().value()))
                  .toList(),
            List.of(), List.of(), notes,
            Optional.of(new SubmittedFile(api.contract().name(), api.contract().content()))));
   }

   /**
    * The value resolution of PRD §9 for the team space, as a generation builds it:
    * the contract, the team's dictionaries, {@code generators.format v1} drawing
    * from its seed; none when the team space has no seed, its masked values then
    * kept to complete rather than the proposal refused (E2.15).
    */
   private Optional<ValueResolution> resolution(TeamSpaceId teamSpaceId) {
      return retrieveSettings.handleIfSeeded(new RetrieveGenerationSettings(teamSpaceId))
            .map(settings -> ValueResolution
                  .of(settings.seed(), settings.examples(), ValueLanguage.of(settings.language()), draws)
                  .with(TeamDictionaryDrafts.dictionaries(settings, draws))
                  .with(TeamDictionaryDrafts.memory(settings, draws)));
   }
}
