package io.github.qa.foundry.infrastructure.github;

import com.fasterxml.jackson.databind.JsonNode;

/** What GitHub answered: its status and its JSON body (empty when none). */
record GitHubAnswer(int status, JsonNode body) {
   boolean succeeded() {
      return status >= 200 && status < 300;
   }

   boolean is(int expected) {
      return status == expected;
   }
}
