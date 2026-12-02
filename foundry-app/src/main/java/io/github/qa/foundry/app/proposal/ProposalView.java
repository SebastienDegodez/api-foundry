package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.proposal.query.ProposalReview;
import java.util.List;
import java.util.Locale;

/** A proposal under review as JSON. */
public record ProposalView(String proposalId, List<FileView> files, List<ItemView> items, int pendingCount,
      boolean approved) {

   /** A proposed file: its repository path and its content. */
   public record FileView(String path, String content) {
   }

   /**
    * A review item: its operation, its name, its technique, its decision, its
    * values with their origins, the notes on them and its scenario.
    */
   public record ItemView(String operation, String itemName, String technique, String decision, List<ValueView> values,
         List<NoteView> notes, ScenarioView scenario) {
   }

   /**
    * The scenario an item comes from: its reference and the origin of its link
    * ({@code tag}, {@code reference}, {@code pattern}); null for an item no
    * scenario produced.
    */
   public record ScenarioView(String reference, String link) {
   }

   /** A value of an item: its path, its JSON text and its origin. */
   public record ValueView(String path, String value, String origin) {
   }

   /** A note on a value of an item: its path and its reason. */
   public record NoteView(String path, String reason) {
   }

   static ProposalView of(ProposalReview review) {
      return new ProposalView(review.proposalId().value(),
            review.files().stream().map(file -> new FileView(file.path(), file.content())).toList(),
            review.items().stream().map(ProposalView::item).toList(), review.pendingCount(), review.approved());
   }

   private static ItemView item(ProposalReview.Item item) {
      return new ItemView(item.key().operation().value(), item.key().itemName().value(), item.technique(),
            item.decision().name().toLowerCase(Locale.ROOT),
            item.values().stream().map(value -> new ValueView(value.path(), value.value(), value.origin())).toList(),
            item.notes().stream().map(note -> new NoteView(note.path(), note.reason())).toList(),
            item.scenario().map(scenario -> new ScenarioView(scenario.reference(), scenario.link())).orElse(null));
   }
}
