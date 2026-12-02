package io.github.qa.foundry.cli;

import io.github.qa.foundry.domain.shared.Language;
import java.util.Map;
import java.util.Optional;

/**
 * The environment variables the CLI reads: the person's language ({@code LANG})
 * and the defaults of its options ({@code FOUNDRY_*}, the names the server
 * reads).
 */
record Environment(Map<String, String> variables) {
   Environment {
      variables = Map.copyOf(variables);
   }

   /** The option's value when given, else the variable's, if set. */
   Optional<String> value(String option, String variable) {
      return Optional.ofNullable(option).or(() -> Optional.ofNullable(variables.get(variable)));
   }

   /**
    * The person's language: {@code --language} when given, else the one of
    * {@code LANG} ({@code fr_FR.UTF-8}), English otherwise.
    */
   Language language(String option) {
      return Language.preferredAmong(value(option, "LANG").map(Environment::tag).stream().toList());
   }

   private static String tag(String locale) {
      return locale.split("\\.", 2)[0].replace('_', '-');
   }
}
