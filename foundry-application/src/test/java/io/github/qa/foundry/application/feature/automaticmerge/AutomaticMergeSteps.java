package io.github.qa.foundry.application.feature.automaticmerge;

import io.github.qa.foundry.application.proposal.command.PullRequestTrace;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.decisionjournal.LineRejectionFilter;
import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.api.ValueDraft;
import io.github.qa.foundry.application.proposal.command.AcceptAutomaticallyHandler;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.CancelAutomaticAcceptance;
import io.github.qa.foundry.application.proposal.command.CancelAutomaticAcceptanceHandler;
import io.github.qa.foundry.application.proposal.command.MergeAutomaticallyHandler;
import io.github.qa.foundry.application.proposal.command.MergeEligibility;
import io.github.qa.foundry.application.proposal.command.OpenPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenPullRequestHandler;
import io.github.qa.foundry.application.proposal.port.AcceptanceSetting;
import io.github.qa.foundry.application.proposal.port.AutomaticMerges;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.application.proposal.port.ForgeMergeOutcome;
import io.github.qa.foundry.application.proposal.port.MergeReadiness;
import io.github.qa.foundry.application.proposal.port.ReviewThreshold;
import io.github.qa.foundry.application.proposal.port.TeamAcceptanceRules;
import io.github.qa.foundry.application.proposal.query.AutomaticMergeReview;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.proposal.query.RetrieveAutomaticMerge;
import io.github.qa.foundry.application.proposal.query.RetrieveAutomaticMergeHandler;
import io.github.qa.foundry.application.teamcontext.api.AutomaticAcceptanceSetting;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAutomaticAcceptance;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAutomaticAcceptanceHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.proposal.AutomaticMerge;
import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.FindingReason;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.MergeState;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.VerdictKind;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import io.github.qa.foundry.application.proposal.command.ProposalLocks;
import io.github.qa.foundry.application.proposal.command.ScheduleAutomaticMerge;
import io.github.qa.foundry.domain.proposal.MergeCommit;
import io.github.qa.foundry.domain.proposal.PullRequestBranches;
import io.github.qa.foundry.domain.proposal.PullRequestLocation;
import io.github.qa.foundry.domain.proposal.PullRequestPin;
import io.github.qa.foundry.domain.shared.BranchName;
import java.time.Duration;
import java.util.concurrent.CopyOnWriteArrayList;
import java.time.Instant;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * Bindings of automatic-merge.feature: a proposal enters through
 * {@code SubmitProposal} followed by the team's rule of automatic acceptance,
 * as the composition root wires it; Karim opens its pull request through
 * {@code OpenPullRequest}, which hands it to the rule of automatic merge
 * ({@code ScheduleAutomaticMerge}); the retries go through
 * {@code MergeAutomaticallyHandler.retryAwaiting}, as the instance's timer
 * calls it. The rules are read by Team context's
 * {@code RetrieveAutomaticAcceptance} from a {@code config.yaml} held in
 * memory, the team's repositories from its list, the administrator's bindings
 * from the scenario. The forge is {@link ScriptedForge}.
 */
public class AutomaticMergeSteps {
   private static final OperationKey OPERATION = new OperationKey("POST /orders");
   private static final String FILE = "examples/order-api-1.3.examples.yaml";
   private static final String DAY = "2026-12-04T";
   private static final ProposalId PROPOSAL = new ProposalId("7f3a9c2e-order-api");

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryDecisionJournal journal = new InMemoryDecisionJournal();
   private final FixedDecisionClock clock = new FixedDecisionClock();
   private final ScriptedDeliveryChecks checks = new ScriptedDeliveryChecks();
   private final LineRejectionFilter filter = new LineRejectionFilter();
   private final DeliveryGate gate = DeliveryGates.gate(filter, checks);
   private final Map<TeamSpaceId, String> configurations = new HashMap<>();
   private final List<TeamBinding> bindings = new ArrayList<>();
   private final ScriptedForge forge = new ScriptedForge();
   private final Merges merges = new Merges(new ArrayList<>());
   private final TeamAcceptanceRules rules = teamSpace -> setting(
         new RetrieveAutomaticAcceptanceHandler(new ConfigurationTexts(configurations))
               .handle(new RetrieveAutomaticAcceptance(teamSpace)));
   private final RepositoryAccess access = new RepositoryAccess(
         teamSpace -> new AllowedRepositories(repositories(configurations.getOrDefault(teamSpace, ""))),
         teamSpace -> new BoundRepositories(bindings.stream().filter(binding -> binding.teamSpace().equals(teamSpace))
               .map(TeamBinding::scope).toList()));
   private final IdentifyRepositoryOwnerHandler owners = new IdentifyRepositoryOwnerHandler(
         () -> new RepositoryOwners(bindings));
   private final ProposalLocks locks = new ProposalLocks();
   private final FlakyJournal mergeJournal = new FlakyJournal(journal, new int[]{0, 0});
   private final MergeAutomaticallyHandler mergeAutomatically = new MergeAutomaticallyHandler(proposals, merges,
         new MergeEligibility(rules, gate, access, owners), forge, mergeJournal, clock, locks,
         MergeAutomaticallyHandler.DEFAULT_MAXIMUM_AGE);
   private final CancelAutomaticAcceptanceHandler cancel = new CancelAutomaticAcceptanceHandler(proposals,
         proposals::save, journal, clock, filter, locks);
   private final List<String> happenings = new CopyOnWriteArrayList<>();
   private Optional<Thread> otherDesk = Optional.empty();
   private final SubmitProposalHandler submitProposal = new SubmitProposalHandler(proposals::save,
         new AcceptAutomaticallyHandler(proposals, proposals::save, journal, clock, gate, rules)::handle);
   private final Map<String, List<ValueDraft>> proposed = new LinkedHashMap<>();

   private TeamSpaceId team;
   private Optional<ProposalId> withdrawal = Optional.empty();

   @Given("^l'heure de la fusion est (\\d{2}:\\d{2})$")
   public void theTimeIs(String time) {
      clock.set(Instant.parse(DAY + time + ":00Z"));
   }

   @Given("^l'heure de la fusion est (\\d{2}:\\d{2}), (\\d+) jours plus tard$")
   public void theTimeIsDaysLater(String time, int days) {
      clock.set(Instant.parse(DAY + time + ":00Z").plus(Duration.ofDays(days)));
   }

   @Given("^l'administrateur a lié « ([^»]+) » à l'équipe « ([^»]+) »$")
   public void theAdministratorBinds(String repository, String teamSpace) {
      bindings.add(new TeamBinding(new TeamSpaceId(teamSpace), new RepositoryScope(Forge.GITHUB, repository)));
   }

   @Given("^« ([^»]+) » écrit dans son config\\.yaml :$")
   public void theTeamWrites(String teamSpace, String text) {
      configurations.put(new TeamSpaceId(teamSpace), text + "\n");
   }

   @Given("^« ([^»]+) » génère « ([^»]+) » avec (\\d+) valeurs « ([^»]+) »$")
   public void theTeamGenerates(String teamSpace, String example, int count, String origin) {
      team = new TeamSpaceId(teamSpace);
      proposed.put(example, values(count, origin));
   }

   @Given("^la génération propose aussi « ([^»]+) » avec (\\d+) valeurs « ([^»]+) »$")
   public void itAlsoProposes(String example, int count, String origin) {
      proposed.put(example, values(count, origin));
   }

   @Given("^Karim accepte lui-même « ([^»]+) »$")
   public void karimAcceptsHimself(String example) {
      submit();
      new AcceptItemHandler(proposals, proposals::save, journal, clock)
            .handle(new AcceptItem(PROPOSAL, team, key(example), new Reviewer("Karim")));
   }

   @Given("^la forge dira la PR prête, de tête « ([^»]+) »(?:, puis refusera : « ([^»]+) »)?$")
   public void theForgeWillSayReady(String head, String refusal) {
      forge.reports(MergeReadiness.READY, head, "");
      Optional.ofNullable(refusal).ifPresent(words -> forge.answersNextMerge(ForgeMergeOutcome.REFUSED, words));
   }

   @Given("^la forge dira la PR (en attente|en conflit|fermée) : « ([^»]+) »$")
   public void theForgeWillSay(String state, String words) {
      Map<String, MergeReadiness> readiness = Map.of("en attente", MergeReadiness.WAITING, "en conflit",
            MergeReadiness.BLOCKED, "fermée", MergeReadiness.CLOSED);
      forge.reports(readiness.get(state), "a1b2c3d", words);
   }

   @Given("^la forge dira la PR #(\\d+) prête, de tête « ([^»]+) »$")
   public void theForgeWillSayAnotherPullRequestReady(String number, String head) {
      forge.reports(number, MergeReadiness.READY, head, "");
   }

   @Given("^la forge dira la PR déjà fusionnée dans « ([^»]+) », de tête « ([^»]+) »$")
   public void theForgeWillSayMerged(String commit, String head) {
      forge.reports(MergeReadiness.MERGED, head, commit);
   }

   @Given("^Karim annule l'acceptation de « ([^»]+) » pendant que Foundry lit la PR$")
   public void karimCancelsWhileTheForgeAnswers(String example) {
      forge.whileTheStatusIsRead(() -> karimCancels(example));
   }

   @Given("^Karim annule l'acceptation de « ([^»]+) » depuis un autre poste pendant que Foundry lit la PR$")
   public void karimCancelsFromAnotherDesk(String example) {
      forge.whileTheStatusIsRead(() -> {
         Thread desk = new Thread(() -> {
            karimCancels(example);
            happenings.add("cancelled");
         });
         otherDesk = Optional.of(desk);
         desk.start();
         try {
            desk.join(Duration.ofMillis(300));
         } catch (InterruptedException interrupted) {
            Thread.currentThread().interrupt();
         }
         happenings.add(desk.isAlive() ? "cancellation waits" : "cancelled meanwhile");
      });
   }

   @Given("^l'administrateur lie aussi « ([^»]+) » à l'équipe « ([^»]+) »$")
   public void theAdministratorAlsoBinds(String repository, String teamSpace) {
      theAdministratorBinds(repository, teamSpace);
   }

   @When("^Foundry reçoit de nouveau la PR ouverte$")
   public void foundryReceivesThePullRequestAgain() {
      mergeAutomatically.schedule(new ScheduleAutomaticMerge(PROPOSAL, team,
            new PullRequestLocation(
                  new PullRequestBranches(RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main"),
                        new BranchName("foundry/order-api-1.3-7f3a9c2e")),
                  ScriptedForge.ADDRESS, new PullRequestPin("42", new MergeCommit(ScriptedForge.PUSHED)))));
   }

   @Then("^l'annulation a attendu la fin de la fusion$")
   public void theCancellationWaited() throws InterruptedException {
      otherDesk.orElseThrow().join(Duration.ofSeconds(5));
      assertEquals(List.of("cancellation waits", "cancelled"), happenings);
   }

   @Given("^la forge dira la PR reciblée sur « ([^»]+) », de tête « ([^»]+) »$")
   public void theForgeWillSayRetargeted(String base, String head) {
      forge.reports(MergeReadiness.RETARGETED, head, base);
   }

   @Given("^la forge dira que l'achèvement de la fusion est en cours$")
   public void theCompletionWillBePending() {
      forge.answersNextMerge(ForgeMergeOutcome.PENDING, "");
   }

   @Given("^le journal de fusion manquera sa (\\d+)(?:re|e) écriture$")
   public void theJournalWillMiss(int write) {
      mergeJournal.failing()[0] = write;
   }

   @Given("^la forge dira que la tête a bougé pendant la fusion$")
   public void theHeadWillMove() {
      forge.answersNextMerge(ForgeMergeOutcome.MOVED, "Head branch was modified");
   }

   @Given("^Karim ouvre la PR sur « ([^»]+) »$")
   public void karimOpensThePullRequest(String repository) {
      if (proposals.find(PROPOSAL, team).isEmpty()) {
         submit();
      }
      new OpenPullRequestHandler(proposals, proposals::save, gate, forge, access, owners, mergeAutomatically::schedule,
            new PullRequestTrace(journal, clock))
            .handle(new OpenPullRequest(PROPOSAL, team, RepositoryBranch.of(Forge.GITHUB, repository, "main"),
                  new Reviewer("Karim")));
   }

   @Then("^Karim ne peut pas ouvrir la PR sur « ([^»]+) », qu'aucun administrateur n'a liée à son équipe$")
   public void karimCannotOpenThePullRequest(String repository) {
      assertThrows(ForgeRepositoryNotFound.class, () -> karimOpensThePullRequest(repository));
   }

   @When("^Foundry relance les fusions en attente$")
   public void foundryRetries() {
      mergeAutomatically.retryAwaiting();
   }

   @When("^un contrôle d'E1\\.10 échoue désormais sur la proposition$")
   public void aCheckNowFails() {
      checks.finds(DeliveryCheck.API_EXAMPLES_VALID,
            new CheckFinding(FindingReason.SCHEMA_VIOLATION, FILE, "unknown property comment"));
   }

   @When("^Karim annule l'acceptation fusionnée de « ([^»]+) »$")
   public void karimCancels(String example) {
      withdrawal = cancel.handle(new CancelAutomaticAcceptance(PROPOSAL, team, key(example), new Reviewer("Karim"),
            new ProposalId("withdrawal-1")));
   }

   @Then("^la forge a fusionné la PR en attendant la tête « ([^»]+) »$")
   public void theForgeMerged(String head) {
      assertEquals(List.of(head), forge.mergedHeads());
   }

   @Then("^la forge n'a fusionné aucune PR$")
   public void theForgeMergedNothing() {
      assertEquals(List.of(), forge.mergedHeads());
   }

   @Then("^la forge a fusionné (\\d+) PR$")
   public void theForgeMergedCount(int count) {
      assertEquals(count, forge.mergedHeads().size());
   }

   @Then("^la forge n'a été interrogée sur aucune PR$")
   public void theForgeWasNotAsked() {
      assertEquals(0, forge.statusReads());
   }

   @Then("^la forge a été interrogée (\\d+) fois$")
   public void theForgeWasAsked(int times) {
      assertEquals(times, forge.statusReads());
   }

   @Then("^la fusion automatique est « (none|awaiting|merging|merged|stopped) »$")
   public void theMergeIs(String state) {
      String read = review().status().map(status -> status.state().name().toLowerCase(Locale.ROOT)).orElse("none");
      assertEquals(state, read);
      review().pullRequest().ifPresent(pullRequest -> assertEquals(ScriptedForge.ADDRESS, pullRequest.address()));
   }

   @Then("^la fusion automatique n'est pas autorisée$")
   public void theMergeIsNotAllowed() {
      assertFalse(review().allowed());
   }

   @Then("^le journal de fusion de « ([^»]+) » garde « ([^»]+) » « ([a-z_]+) » par « ([^»]+) » à (\\d{2}:\\d{2})(?:, (\\d+) jours plus tard)? pour « ([^»]+) »$")
   public void theJournalKeeps(String teamSpace, String example, String decision, String reviewer, String time,
         String days, String reason) {
      List<ProposalItemDecided> kept = entries(new TeamSpaceId(teamSpace), example).stream().filter(
            decided -> decided.ruling().verdict().decision() == VerdictKind.valueOf(decision.toUpperCase(Locale.ROOT)))
            .toList();
      assertEquals(1, kept.size(), kept.toString());
      ProposalItemDecided decided = kept.getFirst();
      assertEquals(new Reviewer(reviewer), decided.ruling().stamp().reviewer());
      assertEquals(
            Instant.parse(DAY + time + ":00Z")
                  .plus(Duration.ofDays(Optional.ofNullable(days).map(Integer::parseInt).orElse(0))),
            decided.ruling().stamp().decidedAt());
      assertEquals(reason, decided.ruling().verdict().reason().text());
   }

   @Then("^le journal de fusion de « ([^»]+) » ne garde aucune fusion$")
   public void theJournalKeepsNoMerge(String teamSpace) {
      assertTrue(journal.decisions(new TeamSpaceId(teamSpace)).stream()
            .map(decided -> decided.ruling().verdict().decision()).noneMatch(
                  kind -> kind == VerdictKind.AUTOMATICALLY_MERGED || kind == VerdictKind.AUTOMATIC_MERGE_STOPPED));
   }

   @Then("^le journal de fusion de « ([^»]+) » garde l'annulation de « ([^»]+) » par « ([^»]+) »$")
   public void theJournalKeepsTheCancellation(String teamSpace, String example, String reviewer) {
      ProposalItemDecided cancelled = entries(new TeamSpaceId(teamSpace), example).stream()
            .filter(decided -> decided.ruling().verdict().decision() == VerdictKind.ACCEPTANCE_CANCELLED).findFirst()
            .orElseThrow();
      assertEquals(new Reviewer(reviewer), cancelled.ruling().stamp().reviewer());
      assertEquals(withdrawal.orElseThrow().value(), cancelled.ruling().verdict().reason().text());
   }

   @Then("^une PR de retrait de « ([^»]+) » est proposée$")
   public void aWithdrawalIsProposed(String example) {
      assertEquals(Optional.of(new ProposalId("withdrawal-1")), withdrawal);
      assertTrue(proposals.find(withdrawal.orElseThrow(), team).orElseThrow().automaticMergeHold().isPresent(),
            "a withdrawal never qualifies for an automatic merge");
      assertEquals(MergeState.MERGED, merges.find(PROPOSAL, team).orElseThrow().status().state());
   }

   private void submit() {
      submitProposal
            .handle(
                  new SubmitProposal(PROPOSAL.value(), team, "Order API", "1.3", "order-api-1.3",
                        List.of(
                              new SubmittedFile(FILE,
                                    proposed.keySet().stream().map(example -> LineRejectionFilter.line(key(example)))
                                          .collect(Collectors.joining("\n")))),
                        proposed.entrySet().stream().map(example -> new ReviewItemDraft(OPERATION, example.getKey(),
                              "nominal", Optional.empty(), example.getValue(), List.of())).toList()));
   }

   private AutomaticMergeReview review() {
      return new RetrieveAutomaticMergeHandler(proposals, merges, rules)
            .handle(new RetrieveAutomaticMerge(PROPOSAL, team));
   }

   private List<ProposalItemDecided> entries(TeamSpaceId teamSpace, String example) {
      return journal.decisions(teamSpace).stream().filter(decided -> decided.item().key().equals(key(example)))
            .toList();
   }

   private static ReviewItemKey key(String example) {
      return new ReviewItemKey(OPERATION, new ItemName(example));
   }

   private static List<ValueDraft> values(int count, String origin) {
      return IntStream.range(0, count)
            .mapToObj(index -> new ValueDraft("response.body.v" + index, "\"v" + index + "\"", origin)).toList();
   }

   /** The repositories a config.yaml lists, one « - owner/name » line each. */
   private static List<RepositoryName> repositories(String configuration) {
      return configuration.lines().map(String::strip).filter(line -> line.startsWith("- "))
            .map(line -> new RepositoryName(Forge.GITHUB, line.substring(2))).toList();
   }

   private static AcceptanceSetting setting(AutomaticAcceptanceSetting setting) {
      return new AcceptanceSetting(setting.allowed(),
            new ReviewThreshold(setting.threshold().threshold().value(), setting.threshold().valid()),
            setting.mergeAllowed());
   }

   /**
    * The journal, missing once the write of that rank, counted from 1: {@code
    * failing[0]} the rank, {@code failing[1]} the writes so far.
    */
   private record FlakyJournal(DecisionJournal journal, int[] failing) implements DecisionJournal {
      @Override
      public void record(TeamSpaceId teamSpaceId, ProposalItemDecided decided) {
         failing[1]++;
         if (failing[1] == failing[0]) {
            throw new IllegalStateException("the journal could not be written");
         }
         journal.record(teamSpaceId, decided);
      }

      @Override
      public List<ProposalItemDecided> decisions(TeamSpaceId teamSpaceId) {
         return journal.decisions(teamSpaceId);
      }
   }

   /** The automatic merges, in memory. */
   private record Merges(List<AutomaticMerge> kept) implements AutomaticMerges {
      @Override
      public void save(AutomaticMerge merge) {
         kept.removeIf(other -> other.isFor(merge.proposalId(), merge.teamSpaceId()));
         kept.add(merge);
      }

      @Override
      public Optional<AutomaticMerge> find(ProposalId proposal, TeamSpaceId teamSpace) {
         return kept.stream().filter(merge -> merge.isFor(proposal, teamSpace)).findFirst();
      }

      @Override
      public List<AutomaticMerge> awaiting() {
         return kept.stream().filter(AutomaticMerge::isAwaiting).toList();
      }
   }

   /** The {@code config.yaml} texts of the team folders, by team space. */
   private record ConfigurationTexts(Map<TeamSpaceId, String> texts) implements TeamFolderFiles {
      @Override
      public Optional<String> dictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) {
         return Optional.empty();
      }

      @Override
      public Optional<String> configurationText(TeamSpaceId teamSpaceId) {
         return Optional.ofNullable(texts.get(teamSpaceId));
      }

      @Override
      public TeamDictionary readDictionary(DictionaryName dictionary, String text) {
         throw new UnsupportedOperationException("no dictionary is read to merge automatically");
      }
   }
}
