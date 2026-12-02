package io.github.qa.foundry.infrastructure.foundry;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;

import java.net.URI;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The person's token reaches a Foundry instance over HTTPS only, plain HTTP on
 * the loopback interface aside; an instance that does not answer is
 * {@link FoundryUnreachable}, naming its address, never the token. The
 * exchanges themselves are proven against a running instance by the journeys of
 * foundry-app.
 */
class FoundryInstanceTest {
   private static final Optional<String> TOKEN = Optional.of("secret-token");

   @Test
   void refusesToSendTheTokenOverPlainHttpOutsideTheLoopback() {
      IllegalArgumentException refused = assertThrows(IllegalArgumentException.class,
            () -> FoundryInstance.at(URI.create("http://foundry.example.com/"), TOKEN, Optional.empty(), "en"));

      assertFalse(refused.getMessage().contains("secret-token"));
   }

   @Test
   void acceptsPlainHttpWithoutAToken() {
      FoundryInstance.at(URI.create("http://foundry.example.com/"), Optional.empty(), Optional.empty(), "en");
   }

   @Test
   void anInstanceThatDoesNotAnswerIsUnreachable() {
      FoundryInstance instance = FoundryInstance.at(URI.create("http://127.0.0.1:9/foundry/"), TOKEN,
            Optional.of("payments-team"), "fr");

      FoundryUnreachable unreachable = assertThrows(FoundryUnreachable.class, () -> instance.proposal("p-1"));

      assertEquals("http://127.0.0.1:9/foundry", unreachable.address());
   }
}
