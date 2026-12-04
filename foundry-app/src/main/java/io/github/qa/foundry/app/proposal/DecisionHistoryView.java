package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.proposal.port.AcceptanceSetting;
import io.github.qa.foundry.application.proposal.query.DecisionEntry;
import io.github.qa.foundry.application.proposal.query.DecisionHistory;
import java.util.List;
import java.util.Locale;

/**
 * The decision journal as JSON (E1.13): each decision with its proposal, item,
 * decision, reason, reviewer, time (ISO-8601, UTC) and, once approved, the
 * delivery that followed, with the link to download it.
 */
public record DecisionHistoryView(List<EntryView> entries, boolean automaticAcceptance, boolean automaticMerge) {
   /**
    * The journal, and whether the team space allows automatic acceptance and
    * automatic merge (E4.3): the overview says « off for this space » when it does
    * not.
    */
   static DecisionHistoryView of(DecisionHistory history, AcceptanceSetting setting) {
      return new DecisionHistoryView(history.entries().stream().map(EntryView::of).toList(), setting.allowed(),
            setting.allowsMerge());
   }

   /** One decision of the journal. */
   public record EntryView(String proposalId, String operation, String itemName, String decision, String reason,
         String reviewer, String decidedAt, DeliveryView delivery) {
      static EntryView of(DecisionEntry entry) {
         return new EntryView(entry.proposalId().value(), entry.item().operation().value(),
               entry.item().itemName().value(), entry.decision().name().toLowerCase(Locale.ROOT), entry.reason().text(),
               entry.reviewer().name(), entry.decidedAt().toString(),
               entry.delivery().map(archive -> new DeliveryView(archive.value(),
                     "/api/proposals/" + entry.proposalId().value() + "/archive")).orElse(null));
      }
   }

   /** The delivery that followed a decision: the examples archive and its link. */
   public record DeliveryView(String archiveName, String href) {
   }
}
