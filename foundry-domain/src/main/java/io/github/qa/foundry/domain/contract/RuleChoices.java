package io.github.qa.foundry.domain.contract;

import java.util.Collection;
import java.util.EnumSet;
import java.util.Map;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * What a team chose for its audit (E1.18): the groups of rules it turns on and
 * the setting of some rules. Refuses with {@link AuditRulesInvalid} a group, a
 * rule or a setting Foundry does not know.
 */
public record RuleChoices(RuleGroups groups, RuleSettings settings) {
   /** The choices as the team writes them: set names, rule to setting. */
   public static RuleChoices of(Collection<String> sets, Map<String, String> levels) {
      return new RuleChoices(
            new RuleGroups(Stream.concat(Stream.of(RuleGroup.FOUNDRY), sets.stream().map(RuleChoices::group))
                  .collect(Collectors.toCollection(() -> EnumSet.noneOf(RuleGroup.class)))),
            new RuleSettings(levels.entrySet().stream()
                  .collect(Collectors.toMap(level -> rule(level.getKey()), level -> setting(level.getValue())))));
   }

   private static RuleGroup group(String set) {
      return RuleGroup.named(set).orElseThrow(() -> new AuditRulesInvalid(set));
   }

   private static String rule(String rule) {
      return Stream.of(rule).filter(RuleGroup::known).findFirst().orElseThrow(() -> new AuditRulesInvalid(rule));
   }

   private static RuleSetting setting(String setting) {
      return RuleSetting.named(setting).orElseThrow(() -> new AuditRulesInvalid(setting));
   }

}
