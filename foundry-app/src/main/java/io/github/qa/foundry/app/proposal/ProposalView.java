package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.proposal.query.ProposalReview;
import java.util.List;
import java.util.Locale;

/** A proposal under review as JSON. */
public record ProposalView(String proposalId, List<FileView> files, List<ItemView> items,
      List<NoteOnProposalView> notes, int pendingCount, boolean approved) {

   /** A proposed file: its repository path and its content. */
   public record FileView(String path, String content) {
   }

   /**
    * A review item: its operation, its name, its technique, its decision, its
    * values with their origins and the notes on them.
    */
   public record ItemView(String operation, String itemName, String technique, String decision, List<ValueView> values,
         List<NoteView> notes) {
   }

   /** A value of an item: its path, its JSON text and its origin. */
   public record ValueView(String path, String value, String origin) {
   }

   /** A note on a value of an item: its path and its reason. */
   public record NoteView(String path, String reason) {
   }

   /** A note on the proposal as a whole: its reason and its parameters. */
   public record NoteOnProposalView(String reason, List<String> parameters) {
   }

   static ProposalView of(ProposalReview review) {
      return new ProposalView(review.proposalId().value(),
            review.files().stream().map(file -> new FileView(file.path(), file.content())).toList(),
            review.items().stream().map(ProposalView::item).toList(),
            review.notes().stream().map(note -> new NoteOnProposalView(note.reason(), note.parameters())).toList(),
            review.pendingCount(), review.approved());
   }

   private static ItemView item(ProposalReview.Item item) {
      return new ItemView(item.key().operation().value(), item.key().itemName().value(), item.technique(),
            item.decision().name().toLowerCase(Locale.ROOT),
            item.values().stream().map(value -> new ValueView(value.path(), value.value(), value.origin())).toList(),
            item.notes().stream().map(note -> new NoteView(note.path(), note.reason())).toList());
   }
}
