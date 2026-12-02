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
    * A review item: its operation, its name, its technique, its versioned
    * algorithm and its decision.
    */
   public record ItemView(String operation, String itemName, String technique, String algorithm, String decision) {
   }

   static ProposalView of(ProposalReview review) {
      return new ProposalView(review.proposalId().value(),
            review.files().stream().map(file -> new FileView(file.path(), file.content())).toList(),
            review.items().stream().map(ProposalView::item).toList(), review.pendingCount(), review.approved());
   }

   private static ItemView item(ProposalReview.Item item) {
      return new ItemView(item.key().operation().value(), item.key().itemName().value(), item.technique(), null,
            item.decision().name().toLowerCase(Locale.ROOT));
   }
}
