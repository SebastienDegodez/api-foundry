package io.github.qa.foundry.application.feature.pathpatterns;

import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.command.ConfirmPathPattern;
import io.github.qa.foundry.application.design.command.ConfirmPathPatternHandler;
import io.github.qa.foundry.application.design.command.CorrectPathPattern;
import io.github.qa.foundry.application.design.command.CorrectPathPatternHandler;
import io.github.qa.foundry.application.design.query.ListPathPatterns;
import io.github.qa.foundry.application.design.query.ListPathPatternsHandler;
import io.github.qa.foundry.application.design.query.ListTrafficCandidates;
import io.github.qa.foundry.application.design.query.ListTrafficCandidatesHandler;
import io.github.qa.foundry.application.design.query.ObservedPathPattern;
import io.github.qa.foundry.application.design.query.PathPatternList;
import io.github.qa.foundry.application.design.query.PathPatterns;
import io.github.qa.foundry.application.design.query.TrafficCandidates;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.trafficreception.InMemoryContracts;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionariesHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.design.NamedSegment;
import io.github.qa.foundry.domain.design.NamingOrigin;
import io.github.qa.foundry.domain.design.NamingSource;
import io.github.qa.foundry.domain.design.PathConfirmation;
import io.github.qa.foundry.domain.design.PathCorrection;
import io.github.qa.foundry.domain.design.PathDecisionStamp;
import io.github.qa.foundry.domain.design.PathPattern;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.design.PatternStatus;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.time.Instant;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.regex.Pattern;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * Bindings of path-patterns.feature: the scenarios enter through Test design's
 * query {@code ListPathPatterns} and commands {@code ConfirmPathPattern} and
 * {@code CorrectPathPattern}, and read the candidates through
 * {@code ListTrafficCandidates}, wired to Traffic observation's
 * {@code ListObservedExchanges}, {@code ListTeamContracts} and Team context's
 * {@code RetrieveTeamDictionaries} as the composition root wires them; every
 * gateway is an in-memory double. Scenario names start with their number (S1_,
 * S2_) so that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class PathPatternsSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final Decider KARIM = new Decider("karim");
   private static final Pattern GENERIC = Pattern.compile("(?i)\\{(param|parameter|arg|argument|var|variable|p)\\d*}");

   private final InMemoryObservedTraffic traffic = new InMemoryObservedTraffic();
   private final InMemoryContracts contracts = new InMemoryContracts();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryPathDecisions decisions = new InMemoryPathDecisions();
   private final ListObservedExchangesHandler observedExchanges = new ListObservedExchangesHandler(traffic, traffic,
         traffic);
   private final ListTeamContractsHandler teamContracts = new ListTeamContractsHandler(
         new ApiOwnership(contracts, new IdentifyRepositoryOwnerHandler(contracts)), contracts,
         new RetrieveDeclaredContractFilesHandler(contracts), new RepositoryDeclaration(contracts), contracts,
         contracts);
   private final ListPathPatternsHandler listPathPatterns = new ListPathPatternsHandler(new PathPatterns(teamContracts,
         contractReader, observedExchanges, new RetrieveTeamDictionariesHandler(decisions), decisions));
   private final ConfirmPathPatternHandler confirmPathPattern = new ConfirmPathPatternHandler(listPathPatterns,
         decisions, decisions);
   private final CorrectPathPatternHandler correctPathPattern = new CorrectPathPatternHandler(listPathPatterns,
         decisions, decisions);
   private final ListTrafficCandidatesHandler listTrafficCandidates = new ListTrafficCandidatesHandler(
         new TrafficCandidates(
               new TrafficFlows(teamContracts, contractReader, contracts,
                     new RetrieveTrafficMappingsHandler(teamSpace -> TrafficMappings.none())),
               observedExchanges, decisions));

   private RuntimeException refusal;

   @Given("Order API 1.3, avec « GET \\/orders\\/\\{orderId} », importée dans Microcks")
   public void orderApiWithOrderIdInMicrocks() {
      ContractDocument order = new ContractDocument("Order API-1.3.yaml", "contrat Order API 1.3 de Microcks");
      contracts.importApi(ApiIdentity.of("Order API", "1.3"), order);
      contractReader.prepare(order.name(),
            ContractMother.restContract("Order API 1.3", List.of(new OperationKey("GET /orders/{orderId}"))));
   }

   @Given("le dictionnaire « {word} » de payments-team, pour le champ {word}, avec « {word} »")
   public void aDictionaryOfPaymentsTeam(String name, String field, String value) {
      decisions.addDictionary(PAYMENTS_TEAM, new TeamDictionary(new DictionaryName(name), field, List.of(value)));
   }

   @Given("payments-team a reçu les appels « {word} {word} » et « {word} {word} »")
   public void paymentsTeamReceivedTwoCalls(String firstMethod, String firstPath, String secondMethod,
         String secondPath) {
      traffic.receive(PAYMENTS_TEAM, List.of(firstMethod + " " + firstPath, secondMethod + " " + secondPath));
   }

   @When("payments-team reçoit ensuite {int} appels « {word} {word} »")
   public void paymentsTeamThenReceives(int count, String method, String path) {
      traffic.receive(PAYMENTS_TEAM, Collections.nCopies(count, method + " " + path));
   }

   @When("Karim ouvre les motifs proposés")
   public void karimOpensTheProposedPatterns() {
      patterns();
   }

   @When("Karim confirme le motif « {word} »")
   public void karimConfirms(String pattern) {
      confirmPathPattern.handle(new ConfirmPathPattern(PAYMENTS_TEAM, pattern, KARIM));
   }

   @When("Karim corrige le motif « {word} » en « {word} »")
   public void karimCorrects(String pattern, String corrected) {
      correctPathPattern.handle(new CorrectPathPattern(PAYMENTS_TEAM, pattern, corrected, KARIM));
   }

   @Given("le journal des motifs de payments-team garde déjà {int} décisions")
   public void theJournalAlreadyKeeps(int count) {
      PathPatternDecided elsewhere = new PathPatternDecided(
            new PathConfirmation(PathPattern.parse("/elsewhere/{elsewhereId}", NamingOrigin.person())),
            new PathDecisionStamp(KARIM, Instant.parse("2026-12-01T09:00:00Z")));
      Collections.nCopies(count, elsewhere).forEach(decided -> decisions.record(PAYMENTS_TEAM, decided));
   }

   @Given("payments-team a reçu des appels sur {int} chemins de forme différente")
   public void paymentsTeamReceivedDistinctShapes(int count) {
      traffic.receive(PAYMENTS_TEAM,
            IntStream.range(0, count).mapToObj(PathPatternsSteps::letters).map(word -> "GET /" + word).toList());
   }

   @When("Karim tente de confirmer le motif « {word} »")
   public void karimTriesToConfirm(String pattern) {
      try {
         karimConfirms(pattern);
      } catch (RuntimeException refused) {
         refusal = refused;
      }
   }

   @Then("le journal des motifs compte {int} décision(s)")
   public void theJournalCounts(int count) {
      assertEquals(count, patterns().decisions().size());
   }

   @Then("{int} motifs sont listés et {int} autres sont comptés")
   public void patternsListedAndCounted(int listed, int hidden) {
      PathPatternList list = patterns();
      assertEquals(listed, list.patterns().size());
      assertEquals(hidden, list.hidden());
   }

   /** A word without digit for each number, so that every path is fixed. */
   private static String letters(int number) {
      return Integer.toString(number, 10).chars().mapToObj(digit -> String.valueOf((char) ('a' + digit - '0')))
            .collect(Collectors.joining("", "shape-", ""));
   }

   @When("Karim tente de corriger le motif « {word} » en « {word} »")
   public void karimTriesToCorrect(String pattern, String corrected) {
      try {
         karimCorrects(pattern, corrected);
      } catch (RuntimeException refused) {
         refusal = refused;
      }
   }

   @Then("le motif « {word} » est proposé à confirmer, pour {int} appel(s)")
   public void thePatternIsProposed(String pattern, int calls) {
      assertPattern(pattern, PatternStatus.PROPOSED, calls);
   }

   @Then("le motif « {word} » est confirmé, pour {int} appel(s)")
   public void thePatternIsConfirmed(String pattern, int calls) {
      assertPattern(pattern, PatternStatus.CONFIRMED, calls);
   }

   @Then("le motif « {word} » est corrigé, pour {int} appel(s)")
   public void thePatternIsCorrected(String pattern, int calls) {
      assertPattern(pattern, PatternStatus.CORRECTED, calls);
   }

   @Then("le paramètre {word} de « {word} » vient du contrat « {} »")
   public void theParameterComesFromTheContract(String name, String pattern, String api) {
      assertOrigin(name, pattern, NamingSource.CONTRACT, api);
   }

   @Then("le paramètre {word} de « {word} » vient du segment précédent « {word} »")
   public void theParameterComesFromThePreviousSegment(String name, String pattern, String segment) {
      assertOrigin(name, pattern, NamingSource.PREVIOUS_SEGMENT, segment);
   }

   @Then("le paramètre {word} de « {word} » vient du dictionnaire « {word} »")
   public void theParameterComesFromTheDictionary(String name, String pattern, String dictionary) {
      assertOrigin(name, pattern, NamingSource.DICTIONARY, dictionary);
   }

   @Then("les motifs citent l'algorithme « {} »")
   public void thePatternsCiteTheAlgorithm(String algorithm) {
      assertEquals(algorithm, patterns().algorithm().text());
   }

   @Then("aucun motif ne porte de nom générique")
   public void noPatternHasAGenericName() {
      List<String> texts = patterns().patterns().stream().map(found -> found.pattern().text()).toList();
      assertTrue(texts.stream().noneMatch(text -> GENERIC.matcher(text).find()), texts.toString());
      assertTrue(texts.stream().allMatch(text -> text.contains("{")), texts.toString());
   }

   @Then("le journal des motifs trace la correction de « {word} » en « {word} » par Karim")
   public void theJournalTracesTheCorrection(String pattern, String corrected) {
      PathPatternDecided latest = patterns().decisions().getFirst();
      PathCorrection correction = (PathCorrection) latest.decision();
      assertEquals(pattern, correction.proposed().text());
      assertEquals(corrected, correction.corrected().text());
      assertEquals(KARIM, latest.stamp().decider());
   }

   @Then("le journal des motifs trace la confirmation de « {word} » puis sa correction, la plus récente en premier")
   public void theJournalTracesTheConfirmationThenTheCorrection(String pattern) {
      List<PathPatternDecided> journal = patterns().decisions();
      assertEquals(2, journal.size());
      assertEquals(pattern, ((PathCorrection) journal.get(0).decision()).proposed().text());
      assertEquals(pattern, ((PathConfirmation) journal.get(1).decision()).pattern().text());
      assertTrue(journal.get(0).stamp().decidedAt().isAfter(journal.get(1).stamp().decidedAt()));
   }

   @Then("les candidats d'Order API 1.3 ne viennent que de « {word} »")
   public void theCandidatesOfOrderApiComeOnlyFrom(String path) {
      List<String> values = new ArrayList<>();
      listTrafficCandidates.handle(new ListTrafficCandidates(PAYMENTS_TEAM)).apis().stream()
            .filter(api -> api.api().equals(ApiIdentity.of("Order API", "1.3"))).flatMap(api -> api.examples().stream())
            .forEach(example -> example.exchange().request().parameters()
                  .forEach((name, value) -> values.add(value.json())));
      assertEquals(List.of("\"" + path.substring(path.lastIndexOf('/') + 1) + "\""), values);
   }

   @Then("la décision est refusée : {word}")
   public void theDecisionIsRefused(String reason) {
      assertEquals(reason, refusal == null ? "accepted" : refusal.getClass().getSimpleName());
   }

   @Then("le journal des motifs est vide")
   public void theJournalIsEmpty() {
      assertEquals(List.of(), patterns().decisions());
   }

   private PathPatternList patterns() {
      return listPathPatterns.handle(new ListPathPatterns(PAYMENTS_TEAM));
   }

   private ObservedPathPattern pattern(String text) {
      List<ObservedPathPattern> found = patterns().patterns().stream()
            .filter(candidate -> candidate.pattern().text().equals(text)).toList();
      assertEquals(1, found.size(), () -> text + " among " + patterns().patterns());
      return found.getFirst();
   }

   private void assertPattern(String text, PatternStatus status, int calls) {
      ObservedPathPattern found = pattern(text);
      assertEquals(status, found.status());
      assertEquals(calls, found.calls());
   }

   private void assertOrigin(String name, String text, NamingSource source, String detail) {
      NamedSegment named = pattern(text).pattern().namedSegments().stream()
            .filter(segment -> segment.name().value().equals(name)).findFirst().orElseThrow();
      assertEquals(source, named.origin().source());
      assertEquals(detail, named.origin().detail());
   }
}
