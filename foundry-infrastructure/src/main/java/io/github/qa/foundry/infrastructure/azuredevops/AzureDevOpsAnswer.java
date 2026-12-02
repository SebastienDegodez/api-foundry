package io.github.qa.foundry.infrastructure.azuredevops;

import com.fasterxml.jackson.databind.JsonNode;

/**
 * What Azure DevOps answered: its status and its JSON body (empty when none).
 */
record AzureDevOpsAnswer(int status, JsonNode body) {
   private static final int SIGN_IN = 203;

   /**
    * Whether Azure DevOps accepted the exchange: 2xx, except 203, its sign-in page
    * for a token it no longer accepts.
    */
   boolean succeeded() {
      return status >= 200 && status < 300 && status != SIGN_IN;
   }

   boolean is(int expected) {
      return status == expected;
   }

   /**
    * Whether Azure DevOps refused the token or its identity (401, 403), or
    * answered its sign-in page (203) for a token expired or revoked.
    */
   boolean forbidden() {
      return status == 401 || status == 403 || status == SIGN_IN;
   }

   /**
    * Whether this is a refusal carrying this Azure DevOps error code (TF401028).
    */
   boolean refusedWith(String code) {
      return status >= 400 && status < 500 && body.path("message").asText().startsWith(code);
   }

   /**
    * The body of a successful answer; any other is {@link AzureDevOpsUnreachable}.
    */
   JsonNode succeededBody() {
      if (!succeeded()) {
         throw new AzureDevOpsUnreachable("Azure DevOps answered " + status);
      }
      return body;
   }
}
