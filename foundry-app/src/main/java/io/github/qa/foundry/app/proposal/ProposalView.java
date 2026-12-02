package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.domain.proposal.CoverageGap;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.Language;
import jakarta.ws.rs.core.HttpHeaders;
import java.util.List;
import java.util.Optional;
import java.util.Locale;

/**
 * A proposal under review as JSON: what it could not cover, and its notices in
 * the request's language.
 */
public record ProposalView(String proposalId, List<FileView> files, List<ItemView> items, List<GapView> uncovered,
      int pendingCount, boolean approved, List<NoticeView> notices) {

   /** A proposed file: its repository path and its content. */
   public record FileView(String path, String content) {
   }

   /**
    * A review item: its operation, its name, its technique, its versioned
    * algorithm and its decision.
    */
   public record ItemView(String operation, String itemName, String technique, String algorithm, String decision) {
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

   static ProposalView of(ProposalReview review, HttpHeaders headers) {
      return new ProposalView(review.proposalId().value(),
            review.files().stream().map(file -> new FileView(file.path(), file.content())).toList(),
            review.items().stream().map(ProposalView::item).toList(),
            review.uncovered().stream().map(gap -> gap(gap, Messages.of(headers))).toList(), review.pendingCount(),
            review.approved(), review.notices().stream().map(notice -> notice(notice, headers)).toList());
   }

   private static NoticeView notice(ProposalReview.Notice notice, HttpHeaders headers) {
      return new NoticeView(notice.operation().value(), notice.reason(),
            Messages.text(Messages.of(headers), notice.reason()));
   }

   private static ItemView item(ProposalReview.Item item) {
      return new ItemView(item.key().operation().value(), item.key().itemName().value(), item.technique(),
            text(item.algorithm()), item.decision().name().toLowerCase(Locale.ROOT));
   }

   private static GapView gap(CoverageGap gap, Language language) {
      return new GapView(gap.operation().value(), gap.field(), gap.provenance().technique(),
            text(gap.provenance().algorithm()), gap.reason(), Messages.text(language, "gap." + gap.reason()));
   }

   private static String text(Optional<AlgorithmRef> algorithm) {
      return algorithm.map(AlgorithmRef::text).orElse(null);
   }
}
