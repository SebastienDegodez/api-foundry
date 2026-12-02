package io.github.qa.foundry.application.feature.llmsimulation;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.design.Payload;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * Bindings of llm-simulation.feature: every scenario enters through
 * {@code GenerateExamples} with an OpenAI-compatible contract and reads the
 * outcome in the examples handed to the APIExamples writer (request and
 * response bodies, status) and in the proposal review (technique of each item,
 * notices). Scenario names start with their number (S1_…S3_).
 */
public class LlmSimulationSteps {
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("default");
   private static final ProposalId PROPOSAL = new ProposalId("proposal-llm-simulation");
   /** The techniques as the scenarios name them, and as the review shows them. */
   private static final Map<String, String> TECHNIQUES = Map.of("erreur déclarée", "declared-error", "nominal",
         "nominal");
   /**
    * The notices as the scenarios read them, and the reason the core returns; the
    * message files of foundry-app hold the text, asserted by LlmSimulationApiIT.
    */
   private static final Map<String, String> NOTICES = Map
         .of("réponse en streaming non prise en charge : le contrat ne décrit pas le flux", "StreamingNotDescribed");
   private static final Pattern EMBEDDING = Pattern.compile("\"embedding\"\\s*:\\s*\\[([^\\]]*)]");

   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final RecordingWriter writer = new RecordingWriter();
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(seededTeamFolder()), contractReader, writer,
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource());
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);

   private OpenAiCompatibleContract contract;
   private Example observed;

   // S1_Karim obtient un exemple nominal pour chaque opération du contrat
   // compatible OpenAI
   @Given("^le contrat compatible OpenAI « ([^»]+) » avec la complétion de chat, les embeddings et la liste des modèles$")
   public void anOpenAiCompatibleContract(String contractName) {
      contract = new OpenAiCompatibleContract(contractName);
      List.of("la complétion de chat", "les embeddings", "la liste des modèles").forEach(contract::declareOperation);
   }

   @Given("^la complétion de chat déclare le message « ([^»]+) » du rôle « ([^»]+) » et la réponse « ([^»]+) » du rôle « ([^»]+) » avec le finish_reason « ([^»]+) »$")
   public void theChatCompletionDeclares(String message, String role, String answer, String answerRole,
         String finishReason) {
      contract.declareExchange("la complétion de chat", Optional.of(chatRequest(message, role)),
            "{\"choices\":[{\"message\":" + chatMessage(answer, answerRole) + ",\"finish_reason\":"
                  + quoted(finishReason) + "}]}");
   }

   @Given("^les embeddings déclarent pour « ([^»]+) » un vecteur de (\\d+) nombres$")
   public void theEmbeddingsDeclare(String input, int dimensions) {
      String vector = IntStream.range(0, dimensions).mapToObj(index -> String.valueOf((index % 100) / 1000.0))
            .collect(Collectors.joining(","));
      contract.declareExchange("les embeddings", Optional.of("{\"input\":" + quoted(input) + "}"),
            "{\"data\":[{\"embedding\":[" + vector + "]}]}");
   }

   @Given("^la liste des modèles déclare le modèle « ([^»]+) »$")
   public void theModelListDeclares(String model) {
      contract.declareExchange("la liste des modèles", Optional.empty(), "{\"data\":[{\"id\":" + quoted(model) + "}]}");
   }

   @When("Karim génère les exemples du contrat compatible OpenAI")
   public void karimGeneratesTheExamples() {
      ContractDocument document = contract.document();
      contractReader.prepare(document.name(), contract.build());
      generateExamples.handle(new GenerateExamples(PROPOSAL.value(), TEAM_SPACE, document));
   }

   @Then("chaque opération du contrat compatible OpenAI reçoit un exemple nominal")
   public void everyOperationGetsANominalExample() {
      List<OperationKey> operations = contract.build().operationKeys();
      assertEquals(3, operations.size(), "le contrat déclare la complétion de chat, les embeddings et les modèles");
      operations.forEach(operation -> assertEquals(1,
            examplesOf(operation).stream().filter(example -> "nominal".equals(techniqueOf(example))).count(),
            operation.value()));
   }

   @Then("^l'exemple nominal de la complétion de chat envoie le message « ([^»]+) » du rôle « ([^»]+) » et répond « ([^»]+) » du rôle « ([^»]+) » avec le finish_reason « ([^»]+) »$")
   public void theNominalChatCompletionIsCoherent(String message, String role, String answer, String answerRole,
         String finishReason) {
      Example nominal = nominal("la complétion de chat");
      assertTrue(member(role, message).matcher(requestBody(nominal)).find(),
            "la requête envoie « " + message + " » du rôle « " + role + " » : " + requestBody(nominal));
      String response = responseBody(nominal);
      assertTrue(member(answerRole, answer).matcher(response).find(),
            "la réponse « " + answer + " » du rôle « " + answerRole + " » : " + response);
      assertTrue(Pattern.compile("\"finish_reason\"\\s*:\\s*" + Pattern.quote(quoted(finishReason))).matcher(response)
            .find(), "finish_reason « " + finishReason + " » : " + response);
   }

   @Then("^l'exemple nominal des embeddings répond pour « ([^»]+) » un vecteur de (\\d+) nombres$")
   public void theNominalEmbeddingHasItsVector(String input, int dimensions) {
      Example nominal = nominal("les embeddings");
      assertTrue(requestBody(nominal).contains(quoted(input)), "la requête porte « " + input + " »");
      Matcher vector = EMBEDDING.matcher(responseBody(nominal));
      assertTrue(vector.find(), "la réponse porte un vecteur");
      assertEquals(dimensions, vector.group(1).split(",").length, "nombres du vecteur");
   }

   @Then("^l'exemple nominal de la liste des modèles répond le modèle « ([^»]+) »$")
   public void theNominalModelListHasTheModel(String model) {
      assertTrue(Pattern.compile("\"id\"\\s*:\\s*" + Pattern.quote(quoted(model)))
            .matcher(responseBody(nominal("la liste des modèles"))).find(), "le modèle « " + model + " »");
   }

   // S2_Karim obtient un exemple qui reproduit la réponse « quota dépassé » du
   // fournisseur
   @Given("^le contrat compatible OpenAI « ([^»]+) » dont la complétion de chat déclare la réponse (\\d{3}) « ([^»]+) »$")
   public void aContractDeclaringAProviderError(String contractName, String status, String message) {
      contract = new OpenAiCompatibleContract(contractName);
      contract.declareError("la complétion de chat", status,
            "{\"error\":{\"message\":" + quoted(message) + ",\"type\":\"insufficient_quota\"}}");
   }

   @Then("^un exemple de la complétion de chat reproduit la réponse (\\d{3}) « ([^»]+) »$")
   public void anExampleReproducesTheProviderError(String status, String message) {
      List<Example> errors = examplesOf(OpenAiCompatibleContract.operation("la complétion de chat")).stream()
            .filter(example -> status.equals(example.response().status())).toList();
      assertEquals(1, errors.size(), "un exemple reproduit la réponse " + status);
      observed = errors.getFirst();
      assertTrue(responseBody(observed).contains(quoted(message)), "la réponse porte « " + message + " »");
   }

   @Then("^l'exemple de la réponse (\\d{3}) porte la technique « ([^»]+) »$")
   public void theProviderErrorExampleCarriesTheTechnique(String status, String technique) {
      assertNotNull(observed, "l'exemple de la réponse " + status + " est observé");
      assertEquals(TECHNIQUES.get(technique), techniqueOf(observed));
   }

   // S3_Karim n'obtient aucun exemple de streaming que le contrat ne décrit pas
   @Given("^le contrat compatible OpenAI « ([^»]+) » dont la complétion de chat reçoit une demande en streaming \\(« stream » à true\\) sans que le contrat décrive le flux$")
   public void aContractWithAnUndescribedStream(String contractName) {
      contract = new OpenAiCompatibleContract(contractName);
      contract.offerStream("la complétion de chat", "{\"stream\":true}");
   }

   @Then("aucun exemple de streaming n'est produit pour la complétion de chat")
   public void noStreamingExampleIsProduced() {
      Pattern streaming = Pattern.compile("\"stream\"\\s*:\\s*true");
      examplesOf(OpenAiCompatibleContract.operation("la complétion de chat")).forEach(example -> {
         assertFalse(example.request().body().map(ExampleValue::json).filter(body -> streaming.matcher(body).find())
               .isPresent(), example.name() + " demande le streaming");
         assertFalse(example.response().payload().map(Payload::mediaType)
               .filter(media -> "text/event-stream".equals(media.value())).isPresent(), example.name());
      });
   }

   @Then("^le rapport signale « ([^»]+) » pour la complétion de chat$")
   public void theReportSignalsTheUndescribedStream(String notice) {
      ProposalReview.Notice expected = new ProposalReview.Notice(
            OpenAiCompatibleContract.operation("la complétion de chat"), NOTICES.get(notice));
      assertTrue(review().notices().contains(expected), "notices : " + review().notices());
   }

   private Example nominal(String operation) {
      return examplesOf(OpenAiCompatibleContract.operation(operation)).stream()
            .filter(example -> "nominal".equals(example.name())).findFirst()
            .orElseThrow(() -> new AssertionError("pas d'exemple nominal pour " + operation));
   }

   private List<Example> examplesOf(OperationKey operation) {
      assertNotNull(writer.written, "les exemples générés sont écrits");
      return writer.written.stream().filter(example -> example.operation().equals(operation)).toList();
   }

   private String techniqueOf(Example example) {
      return review().items().stream()
            .filter(item -> item.key().operation().equals(example.operation())
                  && item.key().itemName().value().equals(example.name()))
            .map(ProposalReview.Item::technique).findFirst()
            .orElseThrow(() -> new AssertionError("l'exemple " + example.name() + " n'est pas proposé"));
   }

   private ProposalReview review() {
      return retrieveProposal.handle(new RetrieveProposal(PROPOSAL, TEAM_SPACE));
   }

   private static String requestBody(Example example) {
      return example.request().body().map(ExampleValue::json).orElse("");
   }

   private static String responseBody(Example example) {
      return example.response().payload().flatMap(Payload::body).map(ExampleValue::json).orElse("");
   }

   private static Pattern member(String role, String content) {
      return Pattern.compile("\"role\"\\s*:\\s*" + Pattern.quote(quoted(role)) + "\\s*,\\s*\"content\"\\s*:\\s*"
            + Pattern.quote(quoted(content)));
   }

   private static String chatRequest(String message, String role) {
      return "{\"messages\":[" + chatMessage(message, role) + "]}";
   }

   private static String chatMessage(String content, String role) {
      return "{\"role\":" + quoted(role) + ",\"content\":" + quoted(content) + "}";
   }

   private static String quoted(String text) {
      return "\"" + text + "\"";
   }

   /**
    * The team space of these scenarios has a seed (story #32): no outcome of story
    * #83 depends on its value.
    */
   private static InMemoryTeamFolder seededTeamFolder() {
      InMemoryTeamFolder folder = new InMemoryTeamFolder();
      folder.configure(TEAM_SPACE, "4211");
      return folder;
   }

   /**
    * Double of the APIExamples writer: keeps the examples it is asked to write.
    * The real YAML writer is proven by the foundry-app integration tests.
    */
   private static final class RecordingWriter implements ApiExamplesWriter {
      private ExampleSet written;

      @Override
      public String write(ApiIdentity api, ExampleSet examples) {
         written = examples;
         return "APIExamples of " + api.displayName();
      }
   }
}
