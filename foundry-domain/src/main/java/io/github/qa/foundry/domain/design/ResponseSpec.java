package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * A declared response: status as text, as APIExamples v1alpha1 requires, and
 * its optional content.
 */
public record ResponseSpec(String status, Optional<DeclaredContent> content) {
   boolean isSuccess() {
      return status.startsWith("2");
   }

   /**
    * Whether it is an error response an example can reproduce: a three-digit
    * status in 4xx or 5xx; {@code default} and ranges such as {@code 4XX} are not.
    */
   boolean isError() {
      return status.matches("[45][0-9][0-9]");
   }

   boolean hasStatus(String other) {
      return status.equals(other);
   }

   /**
    * The response of an example taking this response: same status, nominal
    * payload.
    */
   ExampleResponse nominal(ExampleValues values) {
      return new ExampleResponse(status, content.map(declared -> declared.nominalPayload(values)));
   }
}
