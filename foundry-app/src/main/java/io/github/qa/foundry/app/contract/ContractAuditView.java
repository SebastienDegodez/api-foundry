package io.github.qa.foundry.app.contract;

import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.Finding;
import io.github.qa.foundry.domain.contract.Location;
import java.time.Instant;
import java.util.List;

/**
 * The audit of one contract as JSON (zone 3 of the Audit screen, E1.9): the
 * contract, and each finding with its rule, version, family, level, arguments
 * and places. The page writes each finding with the rule's message.
 */
public record ContractAuditView(String key, String apiName, String apiVersion, String source, String artifact,
      Instant auditedAt, List<FindingView> findings) {
   static ContractAuditView of(ContractAudited audited) {
      return new ContractAuditView(audited.key(), audited.audit().contract().api().name().value(),
            audited.audit().contract().api().version().value(),
            audited.audit().contract().origin().source().identifier(), audited.audit().contract().origin().artifact(),
            audited.auditedAt(), audited.audit().report().findings().values().stream().map(FindingView::of).toList());
   }

   /** One finding: the rule cited and what it saw. */
   public record FindingView(String rule, int version, String citation, String family, String level,
         List<String> arguments, List<PlaceView> places) {
      static FindingView of(Finding finding) {
         return new FindingView(finding.citation().rule().identity().id(),
               finding.citation().rule().identity().version(), finding.citation().rule().identity().text(),
               finding.citation().rule().family().identifier(), finding.level().identifier(),
               finding.observation().arguments().values(),
               finding.observation().locations().values().stream().map(PlaceView::of).toList());
      }
   }

   /** One place: the operation or component, and its line. */
   public record PlaceView(String site, String kind, int line) {
      static PlaceView of(Location location) {
         return new PlaceView(location.site().name(), location.site().kind().identifier(), location.line().number());
      }
   }
}
