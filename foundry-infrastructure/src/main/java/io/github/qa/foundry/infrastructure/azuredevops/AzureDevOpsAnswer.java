package io.github.qa.foundry.infrastructure.azuredevops;

import com.fasterxml.jackson.databind.JsonNode;

/**
 * What Azure DevOps answered: its status and its JSON body (empty when none).
 */
record AzureDevOpsAnswer(int status, JsonNode body) {
   boolean succeeded() {
      return status >= 200 && status < 300;
   }

   boolean is(int expected) {
      return status == expected;
   }

   /** Whether Azure DevOps refused the token or its identity (401, 403). */
   boolean forbidden() {
      return status == 401 || status == 403;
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
