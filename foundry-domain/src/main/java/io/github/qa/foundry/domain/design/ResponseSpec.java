package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * A declared response: status as text, as APIExamples v1alpha1 requires, and
 * its optional content.
 */
public record ResponseSpec(String status, Optional<DeclaredContent> content) {
   boolean hasStatus(String declared) {
      return status.equals(declared);
   }

   boolean isSuccess() {
      return status.startsWith("2");
   }

   /**
    * The response of an example taking this response: same status, nominal
    * payload.
    */
   ExampleResponse nominal() {
      return new ExampleResponse(status, content.map(DeclaredContent::nominalPayload));
   }
}
