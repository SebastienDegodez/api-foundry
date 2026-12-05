package io.github.qa.foundry.application.feature.trafficdictionaryvalues;

import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.AdminBindings;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertNotNull;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.DiscardObservedValue;
import io.github.qa.foundry.application.design.command.DiscardObservedValueHandler;
import io.github.qa.foundry.application.design.query.DictionaryProposalList;
import io.github.qa.foundry.application.design.query.DictionaryProposalList.ProposedValue;
import io.github.qa.foundry.application.design.query.ListDictionaryProposals;
import io.github.qa.foundry.application.design.query.ListDictionaryProposalsHandler;
import io.github.qa.foundry.application.feature.fielddivergences.DivergenceTraffic;
import io.github.qa.foundry.application.feature.fielddivergences.DivergenceTraffic.ServerCall;
import io.github.qa.foundry.application.feature.teammemory.RecordedMemoryJournal;
import io.github.qa.foundry.application.proposal.command.DictionaryAddition;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequestHandler;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.LineKind;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChange;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChangeHandler;
import io.github.qa.foundry.application.proposal.query.TeamFolderChangePreview;
import io.github.qa.foundry.application.teamcontext.api.DiscardTeamValueHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDiscardedValuesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionariesHandler;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.design.ObservedValueNotFound;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.function.Supplier;
import java.util.stream.IntStream;

/**
 * Bindings of traffic-dictionary-values.feature: the traffic of Claire's team
 * kept by an in-memory exchange log and read through Traffic observation's
 * published {@code ListObservedExchanges}, her team's dictionaries in an
 * in-memory team folder, the proposals read and discarded through the use cases
 * of Test design ({@code ListDictionaryProposals},
 * {@code DiscardObservedValue}, the discard kept by Team context's memory
 * journal), and an accepted value previewed and opened through those of
 * Proposal and decision ({@code PreviewTeamFolderChange},
 * {@code OpenTeamFolderPullRequest}) onto an in-memory forge, the edit built,
 * as the web page's resource builds it, from the proposal Test design finds.
 * Each observed value is the response body of one {@code GET /orders/{id}}
 * call, the field written as nested members. Scenario names start with their
 * number (S1_, S2_) so that {@code -Dcucumber.filter.name="^S1_"} runs one
 * scenario.
 */
public class TrafficDictionaryValuesSteps {
   private static final TeamSpaceId CLAIRE_TEAM = new TeamSpaceId("payments-team");
   private static final Reviewer CLAIRE = new Reviewer("Claire");
   private static final TeamFolderWording WORDING = new TeamFolderWording() {
      @Override
      public String title(Language language, String path) {
         return "Modifier " + path;
      }

      @Override
      public String body(Language language, String author, int addedLines, int removedLines) {
         return "Modifié dans Foundry par " + author + " : +" + addedLines + " −" + removedLines;
      }

      @Override
      public String flagged(Language language, String path, String kind) {
         return "Attention : " + path + " (" + kind + ")";
      }
   };

   private final DivergenceTraffic traffic = new DivergenceTraffic();
   private final DictionaryTeamFolder folder = new DictionaryTeamFolder();
   private final RecordedMemoryJournal journal = new RecordedMemoryJournal();
   private final RecordingForge forge = new RecordingForge();
   private final Map<TeamSpaceId, String> repositories = new HashMap<>(Map.of(CLAIRE_TEAM, "payments/order-api"));
   private final RepositoryAccess access = AdminBindings
         .declaredAndBound(teamSpace -> Optional.ofNullable(repositories.get(teamSpace))
               .map(repository -> new AllowedRepositories(List.of(new RepositoryName(Forge.GITHUB, repository))))
               .orElseGet(AllowedRepositories::none));
   private final ListDictionaryProposalsHandler listProposals = new ListDictionaryProposalsHandler(
         new ListObservedExchangesHandler(traffic, traffic, traffic), new RetrieveTeamDictionariesHandler(folder),
         new RetrieveDiscardedValuesHandler(journal));
   private final DiscardObservedValueHandler discard = new DiscardObservedValueHandler(listProposals,
         new DiscardTeamValueHandler(journal));
   private final ReviseTeamFolder revise = new ReviseTeamFolder(folder, folder, journal);
   private final PreviewTeamFolderChangeHandler previewChange = new PreviewTeamFolderChangeHandler(revise,
         teamSpace -> Language.FRENCH, WORDING);
   private final OpenTeamFolderPullRequestHandler openPullRequest = new OpenTeamFolderPullRequestHandler(access,
         new IdentifyRepositoryOwnerHandler(RepositoryOwners::none), revise, teamSpace -> Language.FRENCH, WORDING,
         forge);

   private DictionaryProposalList proposals;
   private TeamFolderChangePreview preview;
   private final List<RuntimeException> refusals = new ArrayList<>();
   private int orders;

   @Given("^l'équipe de Claire tient le dictionnaire « ([^»]+) », champ « ([^»]+) », avec (.+)$")
   public void theDictionaryOfClairesTeam(String name, String field, String values) {
      folder.dictionary(CLAIRE_TEAM, name, field, Arrays.asList(values.split(", ")));
   }

   @Given("^« ([^»]+) » tient le dictionnaire « ([^»]+) », champ « ([^»]+) », avec ([^ ]+) et a autorisé le dépôt « ([^»]+) »$")
   public void anotherTeamHoldsTheDictionaryAndAllowsTheRepository(String teamSpace, String name, String field,
         String value, String repository) {
      folder.dictionary(new TeamSpaceId(teamSpace), name, field, List.of(value));
      repositories.put(new TeamSpaceId(teamSpace), repository);
   }

   @Given("^le trafic de l'équipe de Claire montre (?:encore )?« ([^»]+) » à « ([^»]+) » dans (\\d+) appels?$")
   public void theTrafficOfClairesTeamShows(String field, String value, int calls) {
      List<ServerCall> observed = IntStream.range(0, calls).mapToObj(call -> {
         orders++;
         return new ServerCall("GET", "/orders/" + orders, "", 200, "", body(field, value), Map.of());
      }).toList();
      traffic.export(CLAIRE_TEAM, "order-api", observed);
   }

   @When("^Claire ouvre les propositions de dictionnaire$")
   public void claireOpensTheDictionaryProposals() {
      proposals = listProposals.handle(new ListDictionaryProposals(CLAIRE_TEAM));
   }

   @When("^un membre de « ([^»]+) » ouvre les propositions de dictionnaire$")
   public void aMemberOfAnotherTeamOpensTheDictionaryProposals(String teamSpace) {
      proposals = listProposals.handle(new ListDictionaryProposals(new TeamSpaceId(teamSpace)));
   }

   @When("^Claire accepte « ([^»]+) » de « ([^»]+) » et prévisualise la PR$")
   public void claireAcceptsAndPreviews(String value, String field) {
      preview = attempt(() -> previewChange
            .handle(new PreviewTeamFolderChange(CLAIRE_TEAM, accepted(CLAIRE_TEAM, field, value), CLAIRE)));
   }

   @When("^Claire accepte « ([^»]+) » de « ([^»]+) » et ouvre la PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")
   public void claireAcceptsAndOpens(String value, String field, String branch, String repository) {
      attempt(() -> openPullRequest.handle(new OpenTeamFolderPullRequest(CLAIRE_TEAM,
            accepted(CLAIRE_TEAM, field, value), CLAIRE, RepositoryBranch.of(Forge.GITHUB, repository, branch))));
   }

   @When("^Claire écarte la valeur du trafic « ([^»]+) » de « ([^»]+) »$")
   public void claireDiscards(String value, String field) {
      discard.handle(new DiscardObservedValue(CLAIRE_TEAM, field, value, CLAIRE.name()));
   }

   @Then("^« ([^»]+) » de « ([^»]+) » est proposé au dictionnaire « ([^»]+) » avec (\\d+) observations$")
   public void theValueIsProposedToTheDictionary(String value, String field, String dictionary, int observations) {
      assertEquals(List.of(new ProposedValue(field, value, observations, dictionary)), proposals.proposed());
   }

   @Then("^aucune valeur n'est proposée au dictionnaire$")
   public void noValueIsProposed() {
      DictionaryProposalList read = Optional.ofNullable(proposals)
            .orElseGet(() -> listProposals.handle(new ListDictionaryProposals(CLAIRE_TEAM)));
      assertEquals(List.of(), read.proposed());
   }

   @Then("^la prévisualisation modifie « ([^»]+) » en ajoutant la seule ligne « ([^»]+) »$")
   public void thePreviewAddsTheOnlyLine(String path, String line) {
      assertNotNull(preview, () -> "refused: " + refusals);
      assertEquals(path, preview.path());
      assertEquals(1, preview.addedLines());
      assertEquals(0, preview.removedLines());
      assertEquals(List.of(line), preview.diff().stream().filter(changed -> changed.kind() == LineKind.ADDED)
            .map(changed -> changed.text()).toList());
   }

   @Then("^la PR est ouverte sur « ([^»]+) » avec le seul fichier « ([^»]+) »$")
   public void thePullRequestIsOpenedWithTheOnlyFile(String repository, String path) {
      assertEquals(List.of(), refusals);
      PullRequestDelivery delivery = forge.opened().getFirst();
      assertEquals(repository, delivery.base().repository().value());
      assertEquals(List.of(path), delivery.files().stream().map(ProposedFile::path).toList());
   }

   @Then("^ce dictionnaire se termine par la ligne « ([^»]+) » et garde toutes les autres$")
   public void theDictionaryEndsWithTheLine(String line) {
      String revised = forge.opened().getFirst().files().stream().findFirst().orElseThrow().content();
      String current = folder.dictionaryText(CLAIRE_TEAM, new DictionaryName("order-status.csv")).orElseThrow();
      assertEquals(current + line + "\n", revised);
   }

   @Then("^l'acceptation de « ([^»]+) » de « ([^»]+) » est refusée sans qu'aucune PR ne soit préparée$")
   public void theAcceptanceIsRefused(String value, String field) {
      refusedAcceptance(CLAIRE_TEAM, field, value);
   }

   @Then("^l'acceptation de « ([^»]+) » de « ([^»]+) » par « ([^»]+) » est refusée sans qu'aucune PR ne soit préparée$")
   public void theAcceptanceByAnotherTeamIsRefused(String value, String field, String teamSpace) {
      refusedAcceptance(new TeamSpaceId(teamSpace), field, value);
   }

   private void refusedAcceptance(TeamSpaceId teamSpaceId, String field, String value) {
      attempt(() -> previewChange
            .handle(new PreviewTeamFolderChange(teamSpaceId, accepted(teamSpaceId, field, value), CLAIRE)));
      attempt(
            () -> openPullRequest.handle(new OpenTeamFolderPullRequest(teamSpaceId, accepted(teamSpaceId, field, value),
                  CLAIRE, RepositoryBranch.of(Forge.GITHUB, repositories.get(teamSpaceId), "main"))));
      assertEquals(2, refusals.size(), refusals::toString);
      refusals.forEach(refusal -> assertInstanceOf(ObservedValueNotFound.class, refusal));
      assertEquals(List.of(), forge.opened());
   }

   /** The edit the web page's resource builds from the proposal of a value. */
   private DictionaryAddition accepted(TeamSpaceId teamSpaceId, String field, String value) {
      ProposedValue proposed = listProposals.proposed(teamSpaceId, field, value);
      return new DictionaryAddition(proposed.dictionary(), proposed.value());
   }

   /** A JSON body holding the value at the dotted field, as nested members. */
   private static String body(String field, String value) {
      String json = "\"" + value + "\"";
      List<String> names = Arrays.asList(field.split("\\."));
      for (int index = names.size() - 1; index >= 0; index--) {
         json = "{\"" + names.get(index) + "\":" + json + "}";
      }
      return json;
   }

   private <T> T attempt(Supplier<T> action) {
      try {
         return action.get();
      } catch (RuntimeException refusal) {
         refusals.add(refusal);
         return null;
      }
   }
}
