package io.github.qa.foundry.application.feature.automaticacceptance;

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
import io.github.qa.foundry.application.proposal.api.NoteDraft;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.api.ValueDraft;
import io.github.qa.foundry.application.proposal.command.AcceptAutomaticallyHandler;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.command.CancelAutomaticAcceptance;
import io.github.qa.foundry.application.proposal.command.CancelAutomaticAcceptanceHandler;
import io.github.qa.foundry.application.proposal.port.AcceptanceSetting;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.ReviewThreshold;
import io.github.qa.foundry.application.proposal.port.TeamAcceptanceRules;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.AutomaticAcceptanceSetting;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAutomaticAcceptance;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAutomaticAcceptanceHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.proposal.AutomaticAcceptanceNotFound;
import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.ProposalNote;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.VerdictKind;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.math.BigDecimal;
import java.time.Instant;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * Bindings of automatic-acceptance.feature: a proposal enters through
 * {@code SubmitProposal}, followed by the team's rule as the composition root
 * wires it ({@code AcceptAutomatically}, the rule read by Team context's
 * {@code RetrieveAutomaticAcceptance} from the team folder's
 * {@code config.yaml} held in memory); the cancellation through
 * {@code CancelAutomaticAcceptance}, the command the Review screen calls. Every
 * example is an example of {@code POST /orders}, one line each in the
 * proposal's file, which {@link LineRejectionFilter} edits as the YAML filter
 * edits APIExamples.
 */
public class AutomaticAcceptanceSteps {
   private static final OperationKey OPERATION = new OperationKey("POST /orders");
   private static final String FILE = "examples/order-api-1.3.examples.yaml";
   private static final String UNREADABLE = "<unreadable>";
   private static final String DAY = "2026-12-04T";

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryDecisionJournal journal = new InMemoryDecisionJournal();
   private final FixedDecisionClock clock = new FixedDecisionClock();
   private final ScriptedDeliveryChecks checks = new ScriptedDeliveryChecks();
   private final LineRejectionFilter filter = new LineRejectionFilter();
   private final DeliveryGate gate = DeliveryGates.gate(filter, checks);
   private final Map<TeamSpaceId, String> configurations = new HashMap<>();
   private final TeamAcceptanceRules rules = teamSpace -> setting(
         new RetrieveAutomaticAcceptanceHandler(new ConfigurationTexts(configurations))
               .handle(new RetrieveAutomaticAcceptance(teamSpace)));
   private final Journal failing = new Journal(journal);
   private final AcceptAutomaticallyHandler acceptAutomatically = new AcceptAutomaticallyHandler(proposals,
         proposals::save, failing, clock, gate, rules);
   private final SubmitProposalHandler submitProposal = new SubmitProposalHandler(proposals::save,
         acceptAutomatically::handle);
   private final CancelAutomaticAcceptanceHandler cancel = new CancelAutomaticAcceptanceHandler(proposals,
         proposals::save, journal, clock, filter);
   private final Map<String, Example> proposed = new LinkedHashMap<>();
   private final List<String> extraLines = new ArrayList<>();

   private TeamSpaceId team;
   private ProposalId proposal;
   private List<String> approvedFiles = List.of();
   private Optional<ProposalId> withdrawal = Optional.empty();
   private AutomaticAcceptanceNotFound refusal;
   private int cancellations;

   @Given("^il est (\\d{2}:\\d{2})$")
   public void itIs(String time) {
      clock.set(Instant.parse(DAY + time + ":00Z"));
   }

   @Given("^le fichier « \\.foundry/config\\.yaml » de « ([^»]+) » écrit :$")
   public void theConfigurationWrites(String teamSpace, String text) {
      configurations.put(new TeamSpaceId(teamSpace), text + "\n");
   }

   @Given("^le fichier « \\.foundry/config\\.yaml » de « ([^»]+) » ne se lit pas$")
   public void theConfigurationCannotBeRead(String teamSpace) {
      configurations.put(new TeamSpaceId(teamSpace), UNREADABLE);
   }

   @Given("^une génération de « ([^»]+) » propose « ([^»]+) » avec (\\d+) valeurs? « ([^»]+) »(?: et (\\d+) valeurs? « ([^»]+) »)?$")
   public void aGenerationProposes(String teamSpace, String example, int count, String origin, Integer more,
         String otherOrigin) {
      team = new TeamSpaceId(teamSpace);
      itProposes(example, count, origin, more, otherOrigin);
   }

   @Given("^elle propose « ([^»]+) » avec (\\d+) valeurs? « ([^»]+) »(?: et (\\d+) valeurs? « ([^»]+) »)?$")
   public void itProposes(String example, int count, String origin, Integer more, String otherOrigin) {
      List<ValueDraft> values = new ArrayList<>(values(count, origin, 0));
      Optional.ofNullable(more).ifPresent(extra -> values.addAll(values(extra, otherOrigin, count)));
      proposed.put(example, new Example(values, List.of()));
   }

   @Given("^elle propose « ([^»]+) » avec (\\d+) valeurs « ([^»]+) » et la note « ([^»]+) »$")
   public void itProposesWithANote(String example, int count, String origin, String note) {
      proposed.put(example, new Example(values(count, origin, 0), List.of(new NoteDraft("response.body.v0", note))));
   }

   @Given("^elle propose « ([^»]+) » sans valeur$")
   public void itProposesWithoutValues(String example) {
      proposed.put(example, new Example(List.of(), List.of()));
   }

   @Given("^le fichier proposé contient aussi la clé « ([^»]+) »$")
   public void theFileHoldsASecret(String secret) {
      extraLines.add("# " + secret);
   }

   @Given("^la génération se termine$")
   public void theGenerationEnds() {
      proposal = new ProposalId("order-api-1.3");
      submitProposal.handle(new SubmitProposal(proposal.value(), team, "Order API", "1.3", "order-api-1.3",
            List.of(new SubmittedFile(FILE,
                  Stream.concat(proposed.keySet().stream().map(example -> LineRejectionFilter.line(key(example))),
                        extraLines.stream()).collect(Collectors.joining("\n")))),
            proposed.entrySet().stream().map(example -> new ReviewItemDraft(OPERATION, example.getKey(), "nominal",
                  Optional.empty(), example.getValue().values(), example.getValue().notes())).toList()));
   }

   @Given("^Karim approuve la proposition de l'Order API$")
   public void karimApproves() {
      new ApproveProposalHandler(proposals, proposals::save, gate).handle(new ApproveProposal(proposal, team));
      approvedFiles = files(proposal);
   }

   @Given("^Karim accepte « ([^»]+) »$")
   public void karimAccepts(String example) {
      new AcceptItemHandler(proposals, proposals::save, journal, clock)
            .handle(new AcceptItem(proposal, team, key(example), new Reviewer("Karim")));
   }

   @Given("^Karim annule la fusion automatique de « ([^»]+) »$")
   public void karimCancels(String example) {
      try {
         cancellations++;
         withdrawal = cancel.handle(new CancelAutomaticAcceptance(proposal, team, key(example), new Reviewer("Karim"),
               new ProposalId("withdrawal-" + cancellations)));
      } catch (AutomaticAcceptanceNotFound refused) {
         refusal = refused;
      }
   }

   @Then("^« ([^»]+) » est accepté automatiquement$")
   public void isAcceptedAutomatically(String example) {
      assertEquals(Decision.AUTOMATICALLY_ACCEPTED, item(example).decision());
   }

   @Then("^« ([^»]+) » attend une décision$")
   public void awaitsADecision(String example) {
      assertEquals(Decision.PENDING, item(example).decision());
   }

   @Then("^« ([^»]+) » reste accepté$")
   public void staysAccepted(String example) {
      assertEquals(Decision.ACCEPTED, item(example).decision());
   }

   @Then("^« ([^»]+) » a le score (\\d\\.\\d{2})$")
   public void theScoreIs(String example, String score) {
      assertEquals(Optional.of(new BigDecimal(score)), item(example).confidence().score());
   }

   @Then("^la proposition est approuvée$")
   public void theProposalIsApproved() {
      assertTrue(review(proposal).approved());
   }

   @Then("^le journal de « ([^»]+) » garde « ([^»]+) » accepté automatiquement par « ([^»]+) » à (\\d{2}:\\d{2}) pour « ([^»]+) »$")
   public void theJournalKeepsTheAcceptance(String teamSpace, String example, String reviewer, String time,
         String reason) {
      ProposalItemDecided decided = only(entries(new TeamSpaceId(teamSpace), example));
      assertEquals(VerdictKind.AUTOMATICALLY_ACCEPTED, decided.ruling().verdict().decision());
      assertEquals(new Reviewer(reviewer), decided.ruling().stamp().reviewer());
      assertEquals(Instant.parse(DAY + time + ":00Z"), decided.ruling().stamp().decidedAt());
      assertEquals(reason, decided.ruling().verdict().reason().text());
   }

   @Then("^le journal de « ([^»]+) » ne garde rien sur « ([^»]+) »$")
   public void theJournalKeepsNothingOn(String teamSpace, String example) {
      assertTrue(entries(new TeamSpaceId(teamSpace), example).isEmpty());
   }

   @Then("^le journal de « ([^»]+) » est vide$")
   public void theJournalIsEmpty(String teamSpace) {
      assertTrue(journal.decisions(new TeamSpaceId(teamSpace)).isEmpty());
   }

   @Then("^la revue dit que la fusion automatique est autorisée et que le seuil est invalide$")
   public void theReviewSaysAllowedButInvalid() {
      ProposalReview review = review(proposal);
      assertTrue(review.automaticAcceptance(), "autorisée");
      assertTrue(review.thresholdInvalid(), "seuil invalide");
   }

   @Then("^la revue dit que la fusion automatique n'est pas autorisée$")
   public void theReviewSaysNotAllowed() {
      assertFalse(review(proposal).automaticAcceptance());
   }

   @Then("^aucune PR de retrait n'est proposée$")
   public void noWithdrawal() {
      assertEquals(Optional.empty(), withdrawal);
      assertTrue(proposals.find(new ProposalId("withdrawal-" + cancellations), team).isEmpty());
   }

   @Then("^le journal de « ([^»]+) » garde l'annulation de « ([^»]+) » par « ([^»]+) » à (\\d{2}:\\d{2})$")
   public void theJournalKeepsTheCancellation(String teamSpace, String example, String reviewer, String time) {
      ProposalItemDecided decided = cancellation(new TeamSpaceId(teamSpace), example);
      assertEquals(new Reviewer(reviewer), decided.ruling().stamp().reviewer());
      assertEquals(Instant.parse(DAY + time + ":00Z"), decided.ruling().stamp().decidedAt());
      assertEquals("", decided.ruling().verdict().reason().text());
   }

   @Then("^le journal de « ([^»]+) » garde l'annulation de « ([^»]+) » par « ([^»]+) » avec la PR de retrait$")
   public void theJournalKeepsTheCancellationWithTheWithdrawal(String teamSpace, String example, String reviewer) {
      ProposalItemDecided decided = cancellation(new TeamSpaceId(teamSpace), example);
      assertEquals(new Reviewer(reviewer), decided.ruling().stamp().reviewer());
      assertEquals(withdrawal.orElseThrow().value(), decided.ruling().verdict().reason().text());
   }

   @Then("^une PR de retrait est proposée dont les fichiers ne gardent que « ([^»]+) »$")
   public void aWithdrawalIsProposed(String kept) {
      assertEquals(Optional.of(new ProposalId("withdrawal-" + cancellations)), withdrawal);
      assertEquals(List.of(LineRejectionFilter.line(key(kept))), files(withdrawal.orElseThrow()));
   }

   @Given("^le journal de l'équipe refuse sa (\\d+)e écriture$")
   public void theJournalRefuses(int write) {
      failing.refuse(write);
   }

   @Then("^« ([^»]+) » est retiré$")
   public void isWithdrawn(String example) {
      assertEquals(Decision.WITHDRAWN, item(example).decision());
   }

   @Then("^la PR de retrait n'a aucun exemple à décider et note le retrait de « ([^»]+) »$")
   public void theWithdrawalHasNoItem(String example) {
      ProposalReview review = review(withdrawal.orElseThrow());
      assertTrue(review.items().isEmpty());
      assertEquals(0, review.pendingCount());
      assertEquals(List.of(
            new ProposalNote("AutomaticAcceptanceWithdrawn", List.of(OPERATION.value(), example, proposal.value()))),
            review.notes());
      assertEquals(review(proposal).subject(), review.subject());
   }

   @Then("^la proposition approuvée reste telle qu'elle a été approuvée$")
   public void theApprovedProposalStays() {
      assertTrue(review(proposal).approved());
      assertEquals(approvedFiles, files(proposal));
      assertEquals(2, approvedFiles.size());
   }

   @Then("^l'annulation est refusée : « ([^»]+) » n'est pas accepté automatiquement$")
   public void theCancellationIsRefused(String example) {
      assertEquals(key(example), refusal.key());
   }

   @Then("^le journal de « ([^»]+) » garde une seule annulation$")
   public void theJournalKeepsOneCancellation(String teamSpace) {
      assertEquals(1, journal.decisions(new TeamSpaceId(teamSpace)).stream()
            .filter(decided -> decided.ruling().verdict().decision() == VerdictKind.ACCEPTANCE_CANCELLED).count());
      assertThrows(AutomaticAcceptanceNotFound.class, () -> {
         throw refusal;
      });
   }

   private ProposalItemDecided cancellation(TeamSpaceId teamSpace, String example) {
      return only(entries(teamSpace, example).stream()
            .filter(decided -> decided.ruling().verdict().decision() == VerdictKind.ACCEPTANCE_CANCELLED).toList());
   }

   private static ProposalItemDecided only(List<ProposalItemDecided> decisions) {
      assertEquals(1, decisions.size(), decisions.toString());
      return decisions.getFirst();
   }

   private List<ProposalItemDecided> entries(TeamSpaceId teamSpace, String example) {
      return journal.decisions(teamSpace).stream().filter(decided -> decided.item().key().equals(key(example)))
            .toList();
   }

   private List<String> files(ProposalId id) {
      ProposalReview review = review(id);
      List<ProposedFile> files = review.approved() && id.equals(proposal)
            ? proposals.find(id, team).orElseThrow().approvedSnapshot().files().stream().toList()
            : review.files();
      return files.stream().flatMap(file -> file.content().lines()).toList();
   }

   private ProposalReview review(ProposalId id) {
      return RetrieveProposalHandler.withAcceptance(proposals, rules).handle(new RetrieveProposal(id, team));
   }

   private ProposalReview.Item item(String example) {
      return review(proposal).items().stream().filter(item -> item.key().equals(key(example))).findFirst()
            .orElseThrow();
   }

   private static ReviewItemKey key(String example) {
      return new ReviewItemKey(OPERATION, new ItemName(example));
   }

   private static List<ValueDraft> values(int count, String origin, int from) {
      return IntStream.range(from, from + count)
            .mapToObj(index -> new ValueDraft("response.body.v" + index, "\"v" + index + "\"", origin)).toList();
   }

   private static AcceptanceSetting setting(AutomaticAcceptanceSetting setting) {
      return new AcceptanceSetting(setting.allowed(),
            new ReviewThreshold(setting.threshold().threshold().value(), setting.threshold().valid()));
   }

   /**
    * The journal, refusing the write it is told to refuse, as a full disk would.
    */
   private static final class Journal implements DecisionJournal {
      private final InMemoryDecisionJournal kept;
      private int writes;
      private int refused;

      Journal(InMemoryDecisionJournal kept) {
         this.kept = kept;
      }

      void refuse(int write) {
         refused = write;
      }

      @Override
      public void record(TeamSpaceId teamSpaceId, ProposalItemDecided decided) {
         writes++;
         if (writes == refused) {
            throw new UncheckedIOException(new IOException("journal.jsonl cannot be written"));
         }
         kept.record(teamSpaceId, decided);
      }

      @Override
      public List<ProposalItemDecided> decisions(TeamSpaceId teamSpaceId) {
         return kept.decisions(teamSpaceId);
      }
   }

   /** The values and notes of one proposed example. */
   private record Example(List<ValueDraft> values, List<NoteDraft> notes) {
   }

   /** The {@code config.yaml} texts of the team folders, by team space. */
   private record ConfigurationTexts(Map<TeamSpaceId, String> texts) implements TeamFolderFiles {
      @Override
      public Optional<String> dictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) {
         return Optional.empty();
      }

      @Override
      public Optional<String> configurationText(TeamSpaceId teamSpaceId) {
         if (UNREADABLE.equals(texts.get(teamSpaceId))) {
            throw new UncheckedIOException(new IOException("config.yaml cannot be read"));
         }
         return Optional.ofNullable(texts.get(teamSpaceId));
      }

      @Override
      public TeamDictionary readDictionary(DictionaryName dictionary, String text) {
         throw new UnsupportedOperationException("no dictionary is read to accept automatically");
      }
   }
}
