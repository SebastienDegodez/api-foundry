package io.github.qa.foundry.application.feature.proposalreview;

import io.github.qa.foundry.domain.proposal.ConformanceFinding;
import io.github.qa.foundry.domain.proposal.ConformanceFindings;
import io.github.qa.foundry.domain.proposal.ConformanceReason;
import io.github.qa.foundry.domain.proposal.ProposedDelivery;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.ValueConformance;
import io.github.qa.foundry.domain.proposal.ValueEdit;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;

/**
 * The schema of the scenarios' contract, as the steps state it: the paths it
 * requires and the values an enum allows at a path. Stands in for
 * {@code ContractValueConformance}, which reads a real OpenAPI contract
 * (ContractValueConformanceTest, ExampleEditorJourneyIT).
 */
final class ContractRules implements ValueConformance {
   private final Set<String> required = new HashSet<>();
   private final Map<String, List<String>> enums = new LinkedHashMap<>();

   void require(String path) {
      required.add(path);
   }

   void limit(String path, List<String> allowed) {
      enums.put(path, List.copyOf(allowed));
   }

   @Override
   public ConformanceFindings judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit) {
      String path = edit.path().text();
      if (edit.value().isEmpty()) {
         return found(required.contains(path) ? ConformanceReason.REQUIRED_FIELD : ConformanceReason.EMPTY_VALUE, "");
      }
      List<String> allowed = enums.getOrDefault(path, List.of());
      String value = edit.value().text().replace("\"", "");
      if (allowed.isEmpty() || allowed.contains(value)) {
         return ConformanceFindings.none();
      }
      return found(ConformanceReason.OUT_OF_ENUM, String.join(", ", allowed));
   }

   private static ConformanceFindings found(ConformanceReason reason, String detail) {
      return new ConformanceFindings(List.of(new ConformanceFinding(reason, detail)));
   }
}
