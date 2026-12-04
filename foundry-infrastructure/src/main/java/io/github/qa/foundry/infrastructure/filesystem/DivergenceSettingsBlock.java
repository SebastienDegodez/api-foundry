package io.github.qa.foundry.infrastructure.filesystem;

import com.fasterxml.jackson.databind.JsonNode;
import io.github.qa.foundry.domain.design.ContractUpdateMode;
import io.github.qa.foundry.domain.design.DivergenceHandling;
import io.github.qa.foundry.domain.design.DivergenceMode;
import io.github.qa.foundry.domain.design.DivergenceModes;
import io.github.qa.foundry.domain.design.DivergencePolicy;
import io.github.qa.foundry.domain.design.DivergenceRule;
import io.github.qa.foundry.domain.design.RuleTreatment;
import io.github.qa.foundry.domain.design.RuleTreatments;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.Arrays;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.Optional;
import java.util.stream.StreamSupport;

/**
 * Reads the block {@code divergences} of a team's {@code config.yaml} (E2.6,
 * E2.10, E2.13, PRD §10): {@code mode}, {@code update}, {@code rules} (rule →
 * treatment) and {@code apis} (name, version and mode of each override). A
 * missing key, an unknown value, a rule or a mode Foundry does not know, an
 * override without a valid name or version: the default for that key, never a
 * refusal. At most {@link #OVERRIDES} overrides and {@link #RULES} rules are
 * read.
 */
final class DivergenceSettingsBlock {
   static final int OVERRIDES = 100;
   static final int RULES = 64;

   private DivergenceSettingsBlock() {
   }

   static DivergenceHandling read(JsonNode configuration) {
      JsonNode block = configuration.path("divergences");
      DivergenceMode team = text(block.path("mode")).flatMap(DivergenceMode::named)
            .orElse(DivergenceMode.ALERT_PULL_REQUEST_ON_DEMAND);
      ContractUpdateMode update = text(block.path("update")).flatMap(ContractUpdateMode::named)
            .orElse(ContractUpdateMode.DOCUMENTED_ONLY);
      return new DivergenceHandling(new DivergenceModes(team, overrides(block.path("apis"))),
            new DivergencePolicy(new RuleTreatments(treatments(block.path("rules"))), update));
   }

   private static Map<DivergenceRule, RuleTreatment> treatments(JsonNode rules) {
      Map<DivergenceRule, RuleTreatment> treatments = new LinkedHashMap<>();
      if (!rules.isObject()) {
         return treatments;
      }
      rules.properties().stream().limit(RULES)
            .forEach(entry -> rule(entry.getKey()).ifPresent(rule -> text(entry.getValue())
                  .flatMap(RuleTreatment::named).ifPresent(treatment -> treatments.put(rule, treatment))));
      return treatments;
   }

   private static Map<ApiIdentity, DivergenceMode> overrides(JsonNode apis) {
      Map<ApiIdentity, DivergenceMode> overrides = new LinkedHashMap<>();
      if (!apis.isArray()) {
         return overrides;
      }
      StreamSupport.stream(apis.spliterator(), false).limit(OVERRIDES)
            .forEach(api -> identity(api).ifPresent(identity -> text(api.path("mode")).flatMap(DivergenceMode::named)
                  .ifPresent(mode -> overrides.putIfAbsent(identity, mode))));
      return overrides;
   }

   private static Optional<ApiIdentity> identity(JsonNode api) {
      return text(api.path("api")).flatMap(name -> text(api.path("version")).flatMap(version -> {
         try {
            return Optional.of(ApiIdentity.of(name, version));
         } catch (RuntimeException invalid) {
            return Optional.empty();
         }
      }));
   }

   private static Optional<DivergenceRule> rule(String identifier) {
      return Arrays.stream(DivergenceRule.values()).filter(rule -> rule.identifier().equals(identifier)).findFirst();
   }

   private static Optional<String> text(JsonNode node) {
      return Optional.of(node).filter(JsonNode::isValueNode).map(JsonNode::asText).map(String::strip)
            .filter(value -> !value.isEmpty());
   }
}
