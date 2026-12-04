package io.github.qa.foundry.application.feature.confidencescore;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.api.ValueDraft;
import io.github.qa.foundry.application.proposal.command.CorrectItem;
import io.github.qa.foundry.application.proposal.command.CorrectItemHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.proposal.port.ReviewThreshold;
import io.github.qa.foundry.application.teamcontext.api.ConfidenceThresholdSetting;
import io.github.qa.foundry.application.teamcontext.api.RetrieveConfidenceThreshold;
import io.github.qa.foundry.application.teamcontext.api.RetrieveConfidenceThresholdHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.proposal.ConfidenceScore;
import io.github.qa.foundry.domain.proposal.ConformanceFindings;
import io.github.qa.foundry.domain.proposal.Correction;
import io.github.qa.foundry.domain.proposal.ExampleEditing;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.math.BigDecimal;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * Bindings of confidence-score.feature: every scenario enters through
 * {@code RetrieveProposal}, the query the Review screen and
 * {@code foundry review list} both call (E5.4), with an in-memory proposal
 * store and the team folders' {@code config.yaml} texts in memory, read by Team
 * context's {@code RetrieveConfidenceThreshold} as in production. Every example
 * is an example of {@code GET /pastries/{name}}.
 */
public class ConfidenceScoreSteps {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final ProposalId PASTRY = new ProposalId("api-pastry-2.0");
   private static final OperationKey OPERATION = new OperationKey("GET /pastries/{name}");
   private static final String UNREADABLE = "<unreadable>";

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final Map<TeamSpaceId, String> configurations = new HashMap<>();
   private final SubmitProposalHandler submitProposal = new SubmitProposalHandler(proposals::save);
   private final RetrieveConfidenceThresholdHandler retrieveThreshold = new RetrieveConfidenceThresholdHandler(
         new ConfigurationTexts(configurations));
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals,
         teamSpace -> threshold(retrieveThreshold.handle(new RetrieveConfidenceThreshold(teamSpace))));
   private final CorrectItemHandler correctItem = new CorrectItemHandler(proposals, proposals::save,
         new InMemoryDecisionJournal(), new FixedDecisionClock(),
         new ExampleEditing((delivery, key, edit) -> ConformanceFindings.none(), (files, key, correction) -> files));

   private final Map<String, List<ValueDraft>> proposed = new LinkedHashMap<>();
   private boolean submitted;
   private ProposalReview review;

   @Given("^la revue de « API Pastry 2.0 » propose « ([^»]+) » avec les valeurs :$")
   public void theReviewProposes(String example, DataTable values) {
      proposed.put(example,
            values.asMaps().stream()
                  .map(row -> new ValueDraft(row.get("chemin"), "\"" + row.get("chemin") + "\"", row.get("origine")))
                  .toList());
   }

   @Given("^la revue de « API Pastry 2.0 » propose « ([^»]+) » sans valeur tracée$")
   public void theReviewProposesWithoutValues(String example) {
      proposed.put(example, new ArrayList<>());
   }

   @Given("^le fichier « \\.foundry/config\\.yaml » de l'équipe de Claire fixe « ([^»]+) »$")
   public void claireSTeamSets(String line) {
      configurations.put(PAYMENTS, "seed: 4211\n" + line + "\n");
   }

   @Given("^le fichier « \\.foundry/config\\.yaml » de l'équipe « ([^»]+) » fixe « ([^»]+) »$")
   public void anotherTeamSets(String teamSpace, String line) {
      configurations.put(new TeamSpaceId(teamSpace), "seed: 4211\n" + line + "\n");
   }

   @Given("^le fichier « \\.foundry/config\\.yaml » de l'équipe de Claire ne se lit pas$")
   public void claireSConfigurationCannotBeRead() {
      configurations.put(PAYMENTS, UNREADABLE);
   }

   @When("^l'équipe de Claire écrit « ([^»]+) » dans « \\.foundry/config\\.yaml »$")
   public void claireSTeamWrites(String line) {
      configurations.put(PAYMENTS, "seed: 4211\n" + line + "\n");
   }

   @Given("^Claire a remplacé « ([^»]+) » de « ([^»]+) » par « ([^»]+) »$")
   public void claireCorrected(String path, String example, String value) {
      submitted();
      correctItem.handle(
            new CorrectItem(PASTRY, PAYMENTS, key(example), new Reviewer("Claire"), new Correction(path, value)));
   }

   @When("^Claire ouvre la revue$")
   public void claireOpensTheReview() {
      submitted();
      review = retrieveProposal.handle(new RetrieveProposal(PASTRY, PAYMENTS));
   }

   @Then("^le score de « ([^»]+) » est (\\d\\.\\d{2})$")
   public void theScoreIs(String example, String score) {
      assertEquals(Optional.of(new BigDecimal(score)), item(example).confidence().score());
   }

   @Then("^le détail du score de « ([^»]+) » est :$")
   public void theDetailIs(String example, DataTable expected) {
      ConfidenceScore confidence = item(example).confidence();
      List<Map<String, String>> shares = confidence.shares().stream()
            .map(share -> Map.of("origine", share.kind().text(), "valeurs", String.valueOf(share.values()), "poids",
                  share.kind().weight().toPlainString(), "contribution",
                  confidence.contribution(share).toPlainString()))
            .toList();
      assertEquals(confidence.score().orElseThrow(),
            confidence.contributions().stream().reduce(BigDecimal.ZERO, BigDecimal::add), "contributions add up");
      assertEquals(expected.asMaps(), shares);
   }

   @Then("^le seuil de la revue est (\\d\\.\\d{2})$")
   public void theThresholdIs(String threshold) {
      assertEquals(new BigDecimal(threshold), review.threshold());
   }

   @Then("^« ([^»]+) » est marqué sous le seuil$")
   public void isBelowTheThreshold(String example) {
      assertTrue(item(example).belowThreshold(), example + " sous le seuil");
   }

   @Then("^« ([^»]+) » n'est pas marqué sous le seuil$")
   public void isNotBelowTheThreshold(String example) {
      assertFalse(item(example).belowThreshold(), example + " pas sous le seuil");
   }

   @Then("^« ([^»]+) » n'a pas de score$")
   public void hasNoScore(String example) {
      assertEquals(Optional.empty(), item(example).confidence().score());
      assertTrue(item(example).confidence().shares().isEmpty());
   }

   @Then("^le seuil de la revue est signalé invalide$")
   public void theThresholdIsInvalid() {
      assertTrue(review.thresholdInvalid(), "seuil invalide");
   }

   @Then("^le seuil de la revue n'est pas signalé invalide$")
   public void theThresholdIsValid() {
      assertFalse(review.thresholdInvalid(), "seuil valide");
   }

   private static ReviewThreshold threshold(ConfidenceThresholdSetting setting) {
      return new ReviewThreshold(setting.threshold().value(), setting.valid());
   }

   private void submitted() {
      if (submitted) {
         return;
      }
      submitted = true;
      submitProposal.handle(new SubmitProposal(PASTRY.value(), PAYMENTS, "API Pastry", "2.0", PASTRY.value(),
            List.of(new SubmittedFile("examples/" + PASTRY.value() + ".examples.yaml", "")),
            proposed.entrySet().stream().map(example -> new ReviewItemDraft(OPERATION, example.getKey(),
                  "boundary-values", Optional.empty(), example.getValue(), List.of())).toList()));
   }

   private ProposalReview.Item item(String example) {
      return review.items().stream().filter(item -> item.key().equals(key(example))).findFirst().orElseThrow();
   }

   private static ReviewItemKey key(String example) {
      return new ReviewItemKey(OPERATION, new ItemName(example));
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
         throw new UnsupportedOperationException("no dictionary is read to score a review");
      }
   }
}
