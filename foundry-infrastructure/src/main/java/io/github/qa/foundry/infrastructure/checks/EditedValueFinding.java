package io.github.qa.foundry.infrastructure.checks;

import com.networknt.schema.Error;
import io.github.qa.foundry.domain.proposal.ConformanceFinding;
import io.github.qa.foundry.domain.proposal.ConformanceReason;
import java.util.Map;

/**
 * One error of the validator at an edited value or under it, as a finding
 * (E5.5): its keyword named by a reason, its detail what the schema allows
 * ({@code S, M, L}); an error under the value (an object typed as JSON) adds
 * where, {@code (at email)}. A keyword without a reason of its own is
 * {@code OutOfContract}, with the keyword as detail, never the validator's
 * English text.
 */
final class EditedValueFinding {
   private static final Map<String, ConformanceReason> REASONS = Map.ofEntries(
         Map.entry("enum", ConformanceReason.OUT_OF_ENUM), Map.entry("const", ConformanceReason.OUT_OF_ENUM),
         Map.entry("type", ConformanceReason.WRONG_TYPE), Map.entry("minimum", ConformanceReason.BELOW_MINIMUM),
         Map.entry("exclusiveMinimum", ConformanceReason.BELOW_MINIMUM),
         Map.entry("maximum", ConformanceReason.ABOVE_MAXIMUM),
         Map.entry("exclusiveMaximum", ConformanceReason.ABOVE_MAXIMUM),
         Map.entry("minLength", ConformanceReason.TOO_SHORT), Map.entry("maxLength", ConformanceReason.TOO_LONG),
         Map.entry("pattern", ConformanceReason.PATTERN_MISMATCH),
         Map.entry("format", ConformanceReason.FORMAT_MISMATCH),
         Map.entry("required", ConformanceReason.REQUIRED_FIELD));

   private EditedValueFinding() {
   }

   static ConformanceFinding of(Error error, ValuePlace place, SchemaViolations violations) {
      String keyword = error.getKeyword();
      ConformanceReason reason = REASONS.getOrDefault(keyword, ConformanceReason.OUT_OF_CONTRACT);
      String allowed = reason == ConformanceReason.OUT_OF_CONTRACT ? keyword : violations.allowed(error);
      String below = place.below(error.getInstanceLocation());
      String where = "required".equals(keyword) ? join(below, error.getProperty()) : below;
      if (reason == ConformanceReason.REQUIRED_FIELD) {
         allowed = "";
      }
      return new ConformanceFinding(reason, where.isEmpty() ? allowed : (allowed + " (at " + where + ")").strip());
   }

   private static String join(String below, String property) {
      return below.isEmpty() ? String.valueOf(property) : below + "." + property;
   }
}
