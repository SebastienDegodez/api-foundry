package io.github.qa.foundry.cli;

import com.fasterxml.jackson.databind.JsonNode;
import java.io.PrintStream;
import java.util.Locale;

/**
 * The checks of E1.10 a verdict holds, one line each, as the delivery preview
 * prints them; a check the CLI has no words for is named by its code.
 */
record CheckLines(Messages messages, PrintStream output) {
   void print(JsonNode verdict) {
      verdict.path("checks")
            .forEach(check -> output.println(messages.text("check.line",
                  messages.textOr("check." + check.path("check").asText(), check.path("check").asText()),
                  messages.text("outcome." + check.path("outcome").asText().toLowerCase(Locale.ROOT)))));
   }
}
