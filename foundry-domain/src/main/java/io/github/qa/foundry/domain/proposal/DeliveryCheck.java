package io.github.qa.foundry.domain.proposal;

/** The checks of E1.10, in catalogue order, each with its code. */
public enum DeliveryCheck {
   OPENAPI_VALID("openapi-valid"), API_EXAMPLES_VALID("api-examples-v1alpha1"), OPERATION_KEYS_CONFORM(
         "operation-keys"), ARAZZO_VALID("arazzo-1.1"), NO_SECRET("no-secret"), AI_FILE_FLAGGED("ai-file-flagged");

   private final String code;

   DeliveryCheck(String code) {
      this.code = code;
   }

   /** The check's code: {@code api-examples-v1alpha1}. */
   public String code() {
      return code;
   }
}
