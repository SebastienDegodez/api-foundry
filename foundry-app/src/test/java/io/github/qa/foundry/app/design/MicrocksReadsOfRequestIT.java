package io.github.qa.foundry.app.design;

import static org.junit.jupiter.api.Assertions.assertSame;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.ImportedApi;
import io.quarkus.arc.Arc;
import io.quarkus.test.junit.QuarkusTest;
import jakarta.enterprise.context.control.ActivateRequestContext;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The reads of one request are a bean the application keeps although nothing
 * injects it: {@link OncePerRequestMicrocksContracts} looks it up, and reads
 * Microcks once per request through it (§11 Isolation).
 */
@QuarkusTest
class MicrocksReadsOfRequestIT {
   @Test
   @ActivateRequestContext
   void aRequestKeepsWhatItReadFromMicrocks() {
      var lookup = Arc.container().instance(MicrocksReadsOfRequest.class);
      assertTrue(lookup.isAvailable(), "the reads of a request are a bean");

      MicrocksReadsOfRequest reads = lookup.get();
      List<ImportedApi> first = reads.imported(List::of);
      assertSame(first, Arc.container().instance(MicrocksReadsOfRequest.class).get().imported(() -> {
         throw new AssertionError("Microcks is read twice in one request");
      }));
   }
}
