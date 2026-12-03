package io.github.qa.foundry.application.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.contract.api.ClassifyCompatibility;
import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.ContractCompatibility;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * A classification that fails, whatever the failure, is unavailable (E1.14):
 * the preview and the pull request still show, never a server error.
 */
class ClassifyCompatibilityHandlerTest {
   @Test
   void aClassificationThatFailsIsUnavailable() {
      ClassifyCompatibilityHandler overflowing = new ClassifyCompatibilityHandler(content -> {
         throw new StackOverflowError();
      });
      ClassifyCompatibilityHandler failing = new ClassifyCompatibilityHandler(content -> {
         throw new IllegalStateException("broken shape");
      });
      ContractCompatibility unavailable = new ContractCompatibility("diff.classifier v1", "unavailable", "", "",
            List.of());

      assertEquals(unavailable, overflowing.handle(new ClassifyCompatibility("a", "b")));
      assertEquals(unavailable, failing.handle(new ClassifyCompatibility("a", "b")));
   }
}
