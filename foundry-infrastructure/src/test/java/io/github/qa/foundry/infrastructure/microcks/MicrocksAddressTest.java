package io.github.qa.foundry.infrastructure.microcks;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.net.URI;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * A Microcks served under a base path ({@code https://tools.example/microcks})
 * keeps that base path in every API call.
 */
class MicrocksAddressTest {
   @ParameterizedTest
   @CsvSource({"https://tools.example/microcks, https://tools.example/microcks/api/services?page=0",
         "https://tools.example/microcks/, https://tools.example/microcks/api/services?page=0",
         "http://microcks.microcks:8080, http://microcks.microcks:8080/api/services?page=0"})
   void theBasePathOfTheConfiguredUrlIsKept(String configured, String expected) {
      assertEquals(URI.create(expected), new MicrocksAddress(URI.create(configured)).of("/api/services?page=0"));
   }
}
