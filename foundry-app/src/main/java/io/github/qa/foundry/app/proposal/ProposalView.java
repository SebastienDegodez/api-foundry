package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.domain.proposal.ConfidenceScore;
import io.github.qa.foundry.domain.proposal.CoverageGap;
import io.github.qa.foundry.domain.proposal.OriginShare;
import io.github.qa.foundry.domain.proposal.RepresentedCalls;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.Language;
import jakarta.ws.rs.core.HttpHeaders;
import java.math.BigDecimal;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;
import java.util.Locale;

/**
 * A proposal under review as JSON: the API it is about, its files and items,
 * what it could not cover, its notices in the request's language and the notes
 * on the proposal as a whole, the confidence threshold of the team space,
 * whether the team space writes it wrongly (it then counts as 0.80), and the
 * versioned weights its items are scored with ({@code confidence.origins
 * v1}, E4.3, E4.6), and whether the team allows automatic acceptance above the
 * threshold (E4.3).
 */
public record ProposalView(String proposalId, String apiName, String apiVersion, List<FileView> files,
      List<ItemView> items, List<GapView> uncovered, int pendingCount, boolean approved, List<NoticeView> notices,
      List<NoteOnProposalView> notes, String threshold, boolean thresholdInvalid, String weights,
      boolean automaticAcceptance) {

   /** A proposed file: its repository path and its content. */
   public record FileView(String path, String content) {
   }

   /**
    * A review item: its operation, its name, its technique, its versioned
    * algorithm, its decision, its values with their origins, the notes on them,
    * its scenario and the observed calls it stands for (E2.16), null for an item
    * traffic did not give, and its confidence score.
    */
   public record ItemView(String operation, String itemName, String technique, String algorithm, String decision,
         List<ValueView> values, List<NoteView> notes, ScenarioView scenario, Integer observedCalls,
         ConfidenceView confidence) {
   }

   /**
    * The confidence score of an item (E4.3, E4.6): the score with two decimals,
    * null for an item that traces no value, whether it is below the team's
    * threshold, and the share of each kind of origin.
    */
   public record ConfidenceView(String score, boolean belowThreshold, List<ShareView> shares) {
      static ConfidenceView of(ProposalReview.Item item) {
         ConfidenceScore confidence = item.confidence();
         List<BigDecimal> contributions = confidence.contributions();
         return new ConfidenceView(confidence.score().map(BigDecimal::toPlainString).orElse(null),
               item.belowThreshold(), IntStream.range(0, contributions.size())
                     .mapToObj(index -> share(confidence.shares().get(index), contributions.get(index))).toList());
      }

      private static ShareView share(OriginShare share, BigDecimal contribution) {
         return new ShareView(share.kind().text(), share.values(), share.kind().weight().toPlainString(),
               contribution.toPlainString());
      }
   }

   /**
    * One kind of origin among an item's values ({@code generator},
    * {@code ai-skill}): how many values it gave, its weight and its contribution
    * to the score, decimals as text ({@code 0.60}, {@code 0.36}).
    */
   public record ShareView(String kind, int values, String weight, String contribution) {
   }

   /**
    * The scenario an item comes from: its reference and the origin of its link
    * ({@code tag}, {@code reference}, {@code pattern}); null for an item no
    * scenario produced.
    */
   public record ScenarioView(String reference, String link) {
   }

   /**
    * A value of an item: its path, its JSON text, its origin, that origin in the
    * request's language and its kind ({@code contract}, {@code dictionary},
    * {@code gherkin}, {@code technique}, {@code dispatch}, {@code reviewer} or
    * {@code generator}).
    */
   public record ValueView(String path, String value, String origin, String originText, String kind) {
   }

   /** A note on a value of an item: its path and its reason. */
   public record NoteView(String path, String reason) {
   }

   /**
    * What the generation could not cover: the operation, the field (empty for the
    * whole operation), the technique, its algorithm, the reason code and its
    * message in the request's language.
    */
   public record GapView(String operation, String field, String technique, String algorithm, String reason,
         String message) {
   }

   /**
    * A notice on one operation: its reason and the message of the request's
    * language.
    */
   public record NoticeView(String operation, String reason, String message) {
   }

   /** A note on the proposal as a whole: its reason and its parameters. */
   public record NoteOnProposalView(String reason, List<String> parameters) {
   }

   public static ProposalView of(ProposalReview review, HttpHeaders headers) {
      return new ProposalView(review.proposalId().value(), review.subject().api().name().value(),
            review.subject().api().version().value(),
            review.files().stream().map(file -> new FileView(file.path(), file.content())).toList(),
            review.items().stream().map(item -> item(item, Messages.of(headers))).toList(),
            review.uncovered().stream().map(gap -> gap(gap, Messages.of(headers))).toList(), review.pendingCount(),
            review.approved(), review.notices().stream().map(notice -> notice(notice, headers)).toList(),
            review.notes().stream().map(note -> new NoteOnProposalView(note.reason(), note.parameters())).toList(),
            review.threshold().toPlainString(), review.thresholdInvalid(), ConfidenceScore.WEIGHTS.text(),
            review.automaticAcceptance());
   }

   private static NoticeView notice(ProposalReview.Notice notice, HttpHeaders headers) {
      return new NoticeView(notice.operation().value(), notice.reason(),
            Messages.text(Messages.of(headers), notice.reason()));
   }

   private static ItemView item(ProposalReview.Item item, Language language) {
      return new ItemView(item.key().operation().value(), item.key().itemName().value(), item.technique(),
            text(item.algorithm()), item.decision().name().toLowerCase(Locale.ROOT),
            item.values().stream()
                  .map(value -> new ValueView(value.path(), value.value(), value.origin(),
                        OriginText.of(value.origin(), language), OriginText.kind(value.origin())))
                  .toList(),
            item.notes().stream().map(note -> new NoteView(note.path(), note.reason())).toList(),
            item.scenario().map(scenario -> new ScenarioView(scenario.reference(), scenario.link())).orElse(null),
            item.representedCalls().map(RepresentedCalls::count).orElse(null), ConfidenceView.of(item));
   }

   private static GapView gap(CoverageGap gap, Language language) {
      return new GapView(gap.operation().value(), gap.field(), gap.provenance().technique(),
            text(gap.provenance().algorithm()), gap.reason(), Messages.text(language, "gap." + gap.reason()));
   }

   private static String text(Optional<AlgorithmRef> algorithm) {
      return algorithm.map(AlgorithmRef::text).orElse(null);
   }
}
