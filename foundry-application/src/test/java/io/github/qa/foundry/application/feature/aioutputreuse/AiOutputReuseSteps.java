package io.github.qa.foundry.application.feature.aioutputreuse;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.AiRegeneration;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiCallReason;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.aigapfilling.InMemoryTeamAiChoices;
import io.github.qa.foundry.application.feature.aigapfilling.SimulatedAiEngine;
import io.github.qa.foundry.application.feature.aiprovideradministration.InMemoryAiUsageJournal;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamSkillsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SkillContent;
import io.github.qa.foundry.domain.teamcontext.SkillHeading;
import io.github.qa.foundry.domain.teamcontext.SkillPlace;
import io.github.qa.foundry.domain.teamcontext.SkillReading;
import io.github.qa.foundry.domain.teamcontext.SkillScope;
import io.github.qa.foundry.domain.teamcontext.SkillSource;
import io.github.qa.foundry.domain.teamcontext.SkillVersion;
import java.util.List;
import java.util.Optional;

/**
 * Bindings of ai-output-reuse.feature: Lina's team space with an in-memory team
 * folder, AI choice, journal and AI outputs (InMemoryAiOutputs), generating
 * through the GenerateExamples use case with the AI simulated at its port
 * (SimulatedAiEngine), and reading each example's values and origins in the
 * proposal review (RetrieveProposal). Each generation is a proposal of its own.
 * Scenario names start with their number (S1_…S5_).
 */
public class AiOutputReuseSteps {
   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final InMemoryTeamAiChoices aiChoices = new InMemoryTeamAiChoices();
   private final SimulatedAiEngine engine = new SimulatedAiEngine();
   private final InMemoryAiUsageJournal journal = new InMemoryAiUsageJournal();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, (api, examples) -> "",
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource(),
         new RetrieveAiChoiceHandler(aiChoices), engine, journal,
         new RetrieveTeamSkillsHandler(teamSpace -> this.skills), new InMemoryAiOutputs());
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);

   private List<SkillReading> skills = List.of();
   private TeamSpaceId teamSpace;
   private RestContract contract;
   private ProposalReview review;
   private int generations;

   @Given("^l'espace de Lina, ([a-z-]+), a la graine (\\d+) et autorise l'IA « ([^»]+) »$")
   public void theSpaceHasTheSeedAndAllowsTheAi(String space, String seed, String provider) {
      teamSpace = new TeamSpaceId(space);
      teamFolder.configure(teamSpace, seed);
      aiChoices.choose(teamSpace, new AiProvider(provider));
   }

   @Given("^l'instance de Lina active Copilot CLI avec le modèle « ([^»]+) »$")
   public void theInstanceEnablesCopilotCliWithTheModel(String model) {
      engine.enable(new AiProvider("copilot-cli"), model);
   }

   @Given("^la Claims API 0.9 où « déclarer un sinistre » envoie un « amount » et « estimer un sinistre » un « motif », sans exemple$")
   public void claimsApiWhoseAmountAndMotiveHaveNoExample() {
      prepare(ClaimsAiContracts.claims(Optional.empty()));
   }

   @Given("^le contrat limite désormais « motif » de « estimer un sinistre » à (\\d+) caractères$")
   public void theContractNowLimitsTheMotive(int length) {
      prepare(ClaimsAiContracts.claims(Optional.of(length)));
   }

   @Given("^l'IA (?:propose|proposerait désormais) ([\\d.]+) pour « amount » et « (.+) » pour « motif »$")
   public void theAiProposes(String amount, String motive) {
      engine.proposes("amount", amount);
      engine.proposes("motif", motive);
   }

   @Given("^l'équipe de Lina versionne le skill « ([^»]+) » au commit « ([0-9a-f]{40}) » avec « ([^»]+) »$")
   public void linasTeamVersionsTheSkill(String name, String commit, String instructions) {
      skills = List.of(new SkillReading(
            new SkillSource(new SkillPlace(SkillScope.TEAM, ".foundry/skills/" + name + "/SKILL.md"),
                  SkillVersion.atCommit(commit)),
            Optional.of(new SkillContent(new SkillHeading(Optional.of(name), Optional.of("Ton des sinistres")),
                  instructions))));
   }

   @Given("Lina a généré les exemples de la Claims API 0.9")
   public void linaGenerated() {
      generate(AiRegeneration.NOT_REQUESTED);
   }

   @When("Lina génère à nouveau sans demander l'IA")
   public void linaGeneratesAgainWithoutAskingTheAi() {
      generate(AiRegeneration.NOT_REQUESTED);
   }

   @When("Lina génère à nouveau en demandant l'IA")
   public void linaGeneratesAgainAskingTheAi() {
      generate(AiRegeneration.REQUESTED);
   }

   @Then("^la valeur « ([^»]+) » de « ([^»]+) » vaut (.+)$")
   public void theExampleSendsTheValue(String field, String operation, String value) {
      assertEquals(value, value(ClaimsAiContracts.operation(operation), field).value());
   }

   @Then("^la valeur « ([^»]+) » vient de l'IA « ([^»]+) » au modèle « ([^»]+) »$")
   public void theOriginIsTheAiWithItsProviderAndModel(String field, String provider, String model) {
      assertEquals("ai " + provider + " " + model, value(ClaimsAiContracts.DECLARE, field).origin());
   }

   @Then("l'IA n'a été appelée qu'une fois")
   public void theAiWasCalledOnce() {
      assertEquals(1, engine.questions().size(), "questions : " + engine.questions());
      assertEquals(1, journal.calls(teamSpace).size());
   }

   @Then("l'IA a été appelée deux fois")
   public void theAiWasCalledTwice() {
      assertEquals(2, engine.questions().size(), "questions : " + engine.questions());
   }

   @Then("^le journal de ([a-z-]+) trace le dernier appel comme une régénération demandée$")
   public void theJournalTracesTheLastCallAsARequestedRegeneration(String space) {
      List<AiCallEntry> calls = journal.calls(new TeamSpaceId(space));
      assertEquals(List.of(AiCallReason.UNWRITTEN_GAPS, AiCallReason.REQUESTED_REGENERATION),
            calls.stream().map(entry -> entry.call().reason()).toList());
      assertEquals(2, engine.questions().size());
   }

   @Then("^l'IA n'a été redemandée que pour « ([^»]+) » de « ([^»]+) »$")
   public void theAiWasAskedAgainOnlyFor(String field, String operation) {
      List<AiQuestion> questions = engine.questions();
      assertEquals(2, questions.size(), "questions : " + questions);
      assertEquals(List.of(ClaimsAiContracts.operation(operation).value() + " " + field),
            questions.get(1).fields().stream().map(asked -> asked.operation() + " " + asked.name()).toList());
      assertEquals(List.of(AiCallReason.UNWRITTEN_GAPS, AiCallReason.UNWRITTEN_GAPS),
            journal.calls(teamSpace).stream().map(entry -> entry.call().reason()).toList());
   }

   private void prepare(RestContract claims) {
      contract = claims;
      contractReader.prepare(ClaimsAiContracts.document(contract).name(), contract);
   }

   private void generate(AiRegeneration regeneration) {
      String proposal = "ai-output-reuse-" + ++generations;
      generateExamples.handle(
            new GenerateExamples(proposal, teamSpace, ClaimsAiContracts.document(contract), List.of(), regeneration));
      review = retrieveProposal.handle(new RetrieveProposal(new ProposalId(proposal), teamSpace));
   }

   private ValueProvenance value(OperationKey operation, String field) {
      String path = "request.body." + field;
      return review.items().stream().filter(item -> item.key().operation().equals(operation))
            .flatMap(item -> item.values().stream()).filter(traced -> traced.path().equals(path)).findFirst()
            .orElseThrow(() -> new AssertionError("aucune valeur en " + path + " : " + review.items()));
   }

}
