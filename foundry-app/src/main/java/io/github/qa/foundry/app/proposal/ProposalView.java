package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.domain.proposal.CoverageGap;
import io.github.qa.foundry.domain.proposal.RepresentedCalls;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.Language;
import jakarta.ws.rs.core.HttpHeaders;
import java.util.List;
import java.util.Optional;
import java.util.Locale;

/**
 * A proposal under review as JSON: the API it is about, its files and items,
 * what it could not cover, its notices in the request's language and the notes
 * on the proposal as a whole.
 */
public record ProposalView(String proposalId, String apiName, String apiVersion, List<FileView> files,
      List<ItemView> items, List<GapView> uncovered, int pendingCount, boolean approved, List<NoticeView> notices,
      List<NoteOnProposalView> notes) {

   /** A proposed file: its repository path and its content. */
   public record FileView(String path, String content) {
   }

   /**
    * A review item: its operation, its name, its technique, its versioned
    * algorithm, its decision, its values with their origins, the notes on them,
    * its scenario and the observed calls it stands for (E2.16), null for an item
    * traffic did not give.
    */
   public record ItemView(String operation, String itemName, String technique, String algorithm, String decision,
         List<ValueView> values, List<NoteView> notes, ScenarioView scenario, Integer observedCalls) {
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
            review.notes().stream().map(note -> new NoteOnProposalView(note.reason(), note.parameters())).toList());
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
            item.representedCalls().map(RepresentedCalls::count).orElse(null));
   }

   private static GapView gap(CoverageGap gap, Language language) {
      return new GapView(gap.operation().value(), gap.field(), gap.provenance().technique(),
            text(gap.provenance().algorithm()), gap.reason(), Messages.text(language, "gap." + gap.reason()));
   }

   private static String text(Optional<AlgorithmRef> algorithm) {
      return algorithm.map(AlgorithmRef::text).orElse(null);
   }
}
