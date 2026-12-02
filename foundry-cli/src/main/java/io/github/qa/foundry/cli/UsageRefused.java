package io.github.qa.foundry.cli;

import java.util.List;

/**
 * A command line the CLI does not accept, with the key of its message and the
 * parameters: exit code {@link ExitCode#USAGE}.
 */
final class UsageRefused extends RuntimeException {
   private final String key;
   private final transient List<Object> parameters;

   UsageRefused(String key, Object... parameters) {
      super(key);
      this.key = key;
      this.parameters = List.of(parameters);
   }

   String message(Messages messages) {
      return messages.text(key, parameters.toArray());
   }
}
