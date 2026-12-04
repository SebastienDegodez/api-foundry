package io.github.qa.foundry.application.feature.teamskills;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AskedSkill;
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
import io.github.qa.foundry.application.teamcontext.query.ListTeamSkills;
import io.github.qa.foundry.application.teamcontext.query.ListTeamSkillsHandler;
import io.github.qa.foundry.application.teamcontext.query.TeamSkillList;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SkillVersion;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;

/**
 * Bindings of team-skills.feature: Karim's team space with an in-memory team
 * folder, AI choice and skill files (company and team), generating through the
 * GenerateExamples use case with the AI simulated at its port
 * (SimulatedAiEngine, which records each question, skills included), reading
 * each value's origin in the proposal review (RetrieveProposal), the skills of
 * the space through ListTeamSkills and the AI calls in the in-memory journal.
 * Scenario names start with their number (S1_…S7_).
 */
public class TeamSkillsSteps {
   private static final String PROPOSAL = "team-skills-";

   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final InMemoryTeamAiChoices aiChoices = new InMemoryTeamAiChoices();
   private final InMemoryTeamSkillFiles skillFiles = new InMemoryTeamSkillFiles();
   private final SimulatedAiEngine engine = new SimulatedAiEngine();
   private final InMemoryAiUsageJournal journal = new InMemoryAiUsageJournal();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, (api, examples) -> "",
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource(),
         new RetrieveAiChoiceHandler(aiChoices), engine, journal, new RetrieveTeamSkillsHandler(skillFiles));
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);
   private final ListTeamSkillsHandler listSkills = new ListTeamSkillsHandler(skillFiles);

   private TeamSpaceId teamSpace;
   private RestContract contract;
   private ProposalReview review;
   private TeamSkillList listed;
   private int generations;

   @Given("^l'instance active l'IA « ([^»]+) » avec le modèle « ([^»]+) » pour tous les espaces$")
   public void theInstanceEnablesTheAi(String provider, String model) {
      engine.enable(new AiProvider(provider), model);
   }

   @Given("^l'API Order où « ([^»]+) » envoie un « ([^»]+) » et un « ([^»]+) » sans exemple ni dictionnaire$")
   public void apiOrderWithTwoTextsWithoutExample(String operation, String first, String second) {
      OrderContracts.operation(operation);
      contract = OrderContracts.orderWithTwoTextsWithoutExample(first, second);
      contractReader.prepare(OrderContracts.document(contract).name(), contract);
   }

   @Given("^l'espace ([a-z-]+), graine (\\d+), fait combler ses manques par l'IA « ([^»]+) »$")
   public void theSpaceUsesTheAi(String space, String seed, String provider) {
      teamSpace = new TeamSpaceId(space);
      teamFolder.configure(teamSpace, seed);
      aiChoices.choose(teamSpace, new AiProvider(provider));
   }

   @Given("^l'espace ([a-z-]+), graine (\\d+), n'utilise aucune IA$")
   public void theSpaceUsesNoAi(String space, String seed) {
      teamSpace = new TeamSpaceId(space);
      teamFolder.configure(teamSpace, seed);
   }

   @Given("^l'entreprise versionne le skill « ([^»]+) » : « ([^»]+) » avec la consigne « ([^»]+) »$")
   public void theCompanyVersionsTheSkill(String name, String description, String instructions) {
      skillFiles.company(name, Optional.of(description), instructions, SkillVersion.none());
   }

   @Given("^l'équipe versionne au commit « ([0-9a-f]+) » le skill « ([^»]+) » : « ([^»]+) » avec la consigne « ([^»]+) »$")
   public void theTeamVersionsTheSkillAtTheCommit(String commit, String name, String description, String instructions) {
      skillFiles.team(name, Optional.of(description), instructions, SkillVersion.atCommit(commit));
   }

   @Given("^l'équipe versionne le skill « ([^»]+) » : « ([^»]+) » avec la consigne « ([^»]+) »$")
   public void theTeamVersionsTheSkill(String name, String description, String instructions) {
      skillFiles.team(name, Optional.of(description), instructions, SkillVersion.none());
   }

   @Given("^l'équipe versionne le skill « ([^»]+) » sans description$")
   public void theTeamVersionsTheSkillWithoutDescription(String name) {
      skillFiles.team(name, Optional.empty(), "Toujours des valeurs cassées", SkillVersion.none());
   }

   @Given("^la PR #(\\d+) change le skill « ([^»]+) » au commit « ([0-9a-f]+) » avec la consigne « ([^»]+) »$")
   public void thePullRequestChangesTheSkill(String pullRequest, String name, String commit, String instructions) {
      skillFiles.team(name, Optional.of("Références de paiement"), instructions, SkillVersion.atCommit(commit));
   }

   @Given("^l'IA propose \"([^\"]+)\" pour « ([^»]+) » en citant le skill « ([^»]+) »$")
   public void theAiProposesCitingTheSkill(String value, String field, String skill) {
      engine.proposes(field, "\"" + value + "\"", skill);
   }

   @Given("Karim a généré les exemples de l'Order API")
   @When("^Karim (?:génère les exemples|relance la génération) de l'Order API$")
   public void karimGenerates() {
      String proposal = PROPOSAL + ++generations;
      generateExamples.handle(new GenerateExamples(proposal, teamSpace, OrderContracts.document(contract)));
      review = retrieveProposal.handle(new RetrieveProposal(new ProposalId(proposal), teamSpace));
   }

   @When("Karim consulte les skills de son espace")
   public void karimListsTheSkills() {
      listed = listSkills.handle(new ListTeamSkills(teamSpace));
   }

   @Then("^l'exemple de « ([^»]+) » envoie « ([^»]+) » = \"([^\"]+)\"$")
   public void theExampleSends(String operation, String field, String value) {
      OrderContracts.operation(operation);
      assertEquals("\"" + value + "\"", value(field).value());
   }

   @Then("^la valeur de « ([^»]+) » a pour origine « ([^»]+) »$")
   public void theOriginIs(String field, String origin) {
      assertEquals(origin, value(field).origin());
   }

   @Then("^l'IA a reçu le skill « ([^»]+) » avec sa description et sa consigne$")
   public void theAiReceivedTheSkill(String name) {
      AskedSkill asked = asked(name);
      assertEquals("Numéros de contrat au format maison", asked.description());
      assertEquals("contractNumber : CT-AAAA-NNNNNN", asked.instructions());
   }

   @Then("^l'IA a reçu la consigne « ([^»]+) » du skill « ([^»]+) »$")
   public void theAiReceivedTheInstructions(String instructions, String name) {
      assertEquals(instructions, asked(name).instructions());
   }

   @Then("^l'IA a reçu les skills « ([^»]+) »$")
   public void theAiReceivedTheSkills(String names) {
      assertEquals(Arrays.asList(names.split(", ")), lastQuestion().skills().stream().map(AskedSkill::name).toList());
   }

   @Then("^le skill est refusé avec le fichier « ([^»]+) » et la raison « ([^»]+) »$")
   public void theSkillIsRefused(String file, String reason) {
      assertEquals(List.of(new TeamSkillList.RefusedSkill("team", file, reason)), listed.refused());
   }

   @Then("^les skills retenus sont « ([^»]+) »$")
   public void theSkillsKeptAre(String names) {
      assertEquals(Arrays.asList(names.split(", ")),
            listed.skills().stream().map(TeamSkillList.ListedSkill::name).toList());
   }

   @Then("^aucune consigne envoyée à l'IA ne contient « ([^»]+) »$")
   public void noInstructionsSentHold(String secret) {
      assertTrue(
            engine.questions().stream().flatMap(question -> question.skills().stream())
                  .noneMatch(skill -> (skill.name() + skill.description() + skill.instructions()).contains(secret)),
            "secret sent: " + engine.questions());
   }

   @Then("^le journal de l'appel IA nomme le skill « ([^»]+) »$")
   public void theJournalNamesTheSkill(String skill) {
      assertEquals(skill, journal.calls(teamSpace).getLast().call().skill());
   }

   @Then("aucune question n'est posée à l'IA")
   public void noQuestionIsAsked() {
      assertEquals(List.of(), engine.questions());
   }

   @Then("les skills de l'espace ne sont pas lus")
   public void theSkillsAreNotRead() {
      assertEquals(0, skillFiles.readings());
   }

   private AskedSkill asked(String name) {
      return lastQuestion().skills().stream().filter(skill -> skill.name().equals(name)).findFirst()
            .orElseThrow(() -> new AssertionError("skill non reçu : " + name + " dans " + lastQuestion()));
   }

   private AiQuestion lastQuestion() {
      List<AiQuestion> questions = engine.questions();
      assertTrue(!questions.isEmpty(), "aucune question posée à l'IA");
      return questions.getLast();
   }

   private ValueProvenance value(String field) {
      String path = "request.body." + field;
      return review.items().stream().filter(item -> item.key().operation().equals(OrderContracts.CREATE_CONTRACT))
            .flatMap(item -> item.values().stream()).filter(traced -> traced.path().equals(path)).findFirst()
            .orElseThrow(() -> new AssertionError("aucune valeur en " + path + " : " + review.items()));
   }
}
