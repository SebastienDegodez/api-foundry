package io.github.qa.foundry.app.shared;

import java.util.List;

/**
 * A refused request as JSON: the core's reason, the message in the request's
 * language (kept for the clients that show it as it is) and the parameters of
 * the reason, so that the web page writes the message itself in the language
 * the person chooses afterwards.
 */
public record Refusal(String reason, String message, List<String> parameters) {

   public Refusal {
      parameters = List.copyOf(parameters);
   }

   public Refusal(String reason, String message) {
      this(reason, message, List.of());
   }
}
