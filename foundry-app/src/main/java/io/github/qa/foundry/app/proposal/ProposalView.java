package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import jakarta.ws.rs.core.HttpHeaders;
import java.util.List;
import java.util.Locale;

/** A proposal under review as JSON, its notices in the request's language. */
public record ProposalView(String proposalId, List<FileView> files, List<ItemView> items, int pendingCount,
      boolean approved, List<NoticeView> notices) {

   /** A proposed file: its repository path and its content. */
   public record FileView(String path, String content) {
   }

   /** A review item: its operation, its name, its technique and its decision. */
   public record ItemView(String operation, String itemName, String technique, String decision) {
   }

   /**
    * A notice on one operation: its reason and the message of the request's
    * language.
    */
   public record NoticeView(String operation, String reason, String message) {
   }

   static ProposalView of(ProposalReview review, HttpHeaders headers) {
      return new ProposalView(review.proposalId().value(),
            review.files().stream().map(file -> new FileView(file.path(), file.content())).toList(),
            review.items().stream().map(ProposalView::item).toList(), review.pendingCount(), review.approved(),
            review.notices().stream().map(notice -> notice(notice, headers)).toList());
   }

   private static NoticeView notice(ProposalReview.Notice notice, HttpHeaders headers) {
      return new NoticeView(notice.operation().value(), notice.reason(),
            Messages.text(Messages.of(headers), notice.reason()));
   }

   private static ItemView item(ProposalReview.Item item) {
      return new ItemView(item.key().operation().value(), item.key().itemName().value(), item.technique(),
            item.decision().name().toLowerCase(Locale.ROOT));
   }
}
