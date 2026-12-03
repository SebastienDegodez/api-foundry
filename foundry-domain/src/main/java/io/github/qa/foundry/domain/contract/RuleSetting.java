package io.github.qa.foundry.domain.contract;

import java.util.Arrays;
import java.util.Locale;
import java.util.Optional;

/**
 * How a team sets one audit rule (E1.18): reported as an error, as a warning,
 * or disabled, written {@code error}, {@code warning}, {@code disabled}.
 */
public enum RuleSetting {
   ERROR, WARNING, DISABLED;

   /** The setting written this way; none for any other text. */
   public static Optional<RuleSetting> named(String text) {
      return Arrays.stream(values()).filter(setting -> setting.identifier().equals(text)).findFirst();
   }

   /** The setting of a rule a team does not set: its own level. */
   public static RuleSetting of(RuleLevel level) {
      return valueOf(level.name());
   }

   public String identifier() {
      return name().toLowerCase(Locale.ROOT);
   }

   /** The level its findings are reported at; none when disabled. */
   public Optional<RuleLevel> level() {
      return Optional.of(this).filter(setting -> setting != DISABLED).map(setting -> RuleLevel.valueOf(name()));
   }
}
