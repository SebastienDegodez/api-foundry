package io.github.qa.foundry.application.feature.pullrequestdelivery;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertNull;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescription;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.command.OpenPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenPullRequestHandler;
import io.github.qa.foundry.application.proposal.command.PullRequestTrace;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.teamcontext.AdminBindings;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.DeliveryBlocked;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.FindingReason;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.VerdictKind;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.RepositoryOwnedByAnotherTeam;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import java.net.URI;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.IntStream;

/**
 * Bindings of pull-request-from-review.feature: the scenarios enter through the
 * use cases the Review and Preview screens call ({@code AcceptItem},
 * {@code EditPullRequestDescription}, {@code OpenPullRequest}), with an
 * in-memory proposal store and decision journal, a fixed clock, the scripted
 * double of the gateway DeliveryChecks and an in-memory forge (the GitHub
 * adapter itself is proven against GitHub simulated by Microcks in
 * foundry-app). Scenario names start with their number (S1_, S2_).
 */
public class PullRequestFromReviewSteps {
   private static final TeamSpaceId CLAIMS_QA = new TeamSpaceId("claims-qa-team");
   private static final ProposalId PROPOSAL = new ProposalId("c1a1e5a0-0906-4b8e-9c3a-0e5f1a2b3c4d");
   private static final Reviewer LINA = new Reviewer("Lina");
   private static final Map<String, DeliveryCheck> CHECKS = Map.of("APIExamples valid against the v1alpha1 schema",
         DeliveryCheck.API_EXAMPLES_VALID);
   private static final List<ReviewItemDraft> SIX_EXAMPLES = IntStream.rangeClosed(1, 6)
         .mapToObj(number -> new ReviewItemDraft(new OperationKey("POST /claims"), "claim " + number, "nominal"))
         .toList();

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryDecisionJournal journal = new InMemoryDecisionJournal();
   private final FixedDecisionClock clock = new FixedDecisionClock();
   private final ScriptedDeliveryChecks checks = new ScriptedDeliveryChecks();
   private final List<PullRequestDelivery> sent = new ArrayList<>();
   private final PullRequestForge forge = delivery -> {
      sent.add(delivery);
      return new OpenedPullRequest(
            URI.create("https://github.com/" + delivery.base().repository().value() + "/pull/" + sent.size()),
            delivery.branch());
   };
   private final List<TeamBinding> bindings = new ArrayList<>();
   private final OpenPullRequestHandler openPullRequest = new OpenPullRequestHandler(proposals, proposals::save,
         DeliveryGates.gate(DeliveryGates.KEEP_FILES, checks), forge,
         AdminBindings.declaredAndBound(
               teamSpace -> new AllowedRepositories(List.of(new RepositoryName(Forge.GITHUB, "claims/claims-api"),
                     new RepositoryName(Forge.GITHUB, "payments/order-api")))),
         new IdentifyRepositoryOwnerHandler(() -> new RepositoryOwners(bindings)), opened -> {
         }, new PullRequestTrace(journal, clock));

   private OpenedPullRequest opened;
   private RuntimeException refusal;

   @Given("^the proposal of Claims API 0.9 holds 6 examples Lina accepted$")
   public void sixExamplesLinaAccepted() {
      new SubmitProposalHandler(proposals::save)
            .handle(new SubmitProposal(PROPOSAL.value(), CLAIMS_QA, "Claims API", "0.9", "claims-api-0.9",
                  List.of(new SubmittedFile("examples/claims-api-0.9.examples.yaml",
                        "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\n")),
                  SIX_EXAMPLES, List.of(), List.of(), List.of(), Optional.empty()));
      AcceptItemHandler accept = new AcceptItemHandler(proposals, proposals::save, journal, clock);
      SIX_EXAMPLES.forEach(example -> accept.handle(new AcceptItem(PROPOSAL, CLAIMS_QA,
            new ReviewItemKey(example.operation(), new ItemName(example.itemName())), LINA)));
   }

   @Given("^Lina reviewed the pull request title \"([^\"]+)\" and description \"([^\"]+)\"$")
   public void linaReviewedTheText(String title, String body) {
      new EditPullRequestDescriptionHandler(proposals, proposals::save)
            .handle(new EditPullRequestDescription(PROPOSAL, CLAIMS_QA, title, body));
   }

   @Given("^the check \"([^\"]+)\" fails on \"([^\"]+)\"$")
   public void theCheckFails(String check, String path) {
      checks.finds(CHECKS.get(check), new CheckFinding(FindingReason.UNKNOWN_PROPERTY, path, "operations"));
   }

   @Given("^an administrator bound \"([^\"]+)\" to the team \"([^\"]+)\"$")
   public void anAdministratorBound(String repository, String team) {
      bindings.add(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GITHUB, repository)));
   }

   @When("^Lina opens the pull request onto \"([^\"]+)\" of \"([^\"]+)\"$")
   public void linaOpensThePullRequest(String base, String repository) {
      try {
         opened = openPullRequest.handle(
               new OpenPullRequest(PROPOSAL, CLAIMS_QA, RepositoryBranch.of(Forge.GITHUB, repository, base), LINA));
      } catch (DeliveryBlocked | ForgeRepositoryNotFound | RepositoryOwnedByAnotherTeam refused) {
         refusal = refused;
      }
   }

   @Then("^the forge opened the pull request titled \"([^\"]+)\" described \"([^\"]+)\"$")
   public void theForgeOpenedThePullRequest(String title, String body) {
      assertEquals(1, sent.size(), "one pull request is opened");
      assertEquals(List.of(title, body),
            List.of(sent.get(0).description().title().value(), sent.get(0).description().body().value()));
   }

   @Then("^the journal traces (\\d+) openings of \"([^\"]+)\" by \"([^\"]+)\"$")
   public void theJournalTracesTheOpenings(int count, String address, String person) {
      assertEquals(URI.create(address), opened.address());
      List<ProposalItemDecided> openings = openings();
      assertEquals(count, openings.size(), "one opening per example delivered");
      assertEquals(List.of(List.of(address, person, clock.now().toString())),
            openings.stream()
                  .map(decided -> List.of(decided.ruling().verdict().reason().text(),
                        decided.ruling().stamp().reviewer().name(), decided.ruling().stamp().decidedAt().toString()))
                  .distinct().toList());
      assertEquals(SIX_EXAMPLES.stream().map(ReviewItemDraft::itemName).toList(),
            openings.stream().map(decided -> decided.item().key().itemName().value()).toList());
   }

   @Then("^nothing is opened and the refusal names the failed check \"([^\"]+)\"$")
   public void theRefusalNamesTheFailedCheck(String check) {
      DeliveryBlocked blocked = assertInstanceOf(DeliveryBlocked.class, refusal, "a failed check blocks the opening");
      assertEquals(List.of(CHECKS.get(check)), blocked.failed().stream().map(result -> result.check()).toList());
      nothingOpened();
   }

   @Then("^nothing is opened and the refusal names the repository \"([^\"]+)\" of the team \"([^\"]+)\"$")
   public void theRefusalNamesTheOwner(String repository, String team) {
      RepositoryOwnedByAnotherTeam refused = assertInstanceOf(RepositoryOwnedByAnotherTeam.class, refusal);
      assertEquals(List.of(new RepositoryName(Forge.GITHUB, repository), List.of(new TeamSpaceId(team))),
            List.of(refused.repository(), refused.owner().teams()));
      nothingOpened();
   }

   @Then("^nothing is opened and the refusal says Foundry does not reach \"([^\"]+)\" of \"([^\"]+)\"$")
   public void theRefusalSaysNotReached(String base, String repository) {
      ForgeRepositoryNotFound refused = assertInstanceOf(ForgeRepositoryNotFound.class, refusal);
      assertEquals(RepositoryBranch.of(Forge.GITHUB, repository, base), refused.base());
      nothingOpened();
   }

   @Then("^the journal traces no opening$")
   public void theJournalTracesNoOpening() {
      assertEquals(List.of(), openings());
   }

   private void nothingOpened() {
      assertNull(opened, "no pull request is opened");
      assertEquals(List.of(), sent, "nothing is sent to the forge");
   }

   private List<ProposalItemDecided> openings() {
      return journal.decisions(CLAIMS_QA).stream()
            .filter(decided -> decided.ruling().verdict().decision() == VerdictKind.PULL_REQUEST_OPENED).toList();
   }
}
