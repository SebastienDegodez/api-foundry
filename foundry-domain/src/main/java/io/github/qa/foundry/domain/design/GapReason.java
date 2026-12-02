package io.github.qa.foundry.domain.design;

/**
 * Why a technique could not cover a field: nothing to vary, or no declared
 * validation error response for its invalid values (E1.2).
 */
public enum GapReason {
   NO_CONSTRAINT("no-constraint"), NO_ERROR_RESPONSE("no-error-response");

   private final String text;

   GapReason(String text) {
      this.text = text;
   }

   public String text() {
      return text;
   }
}
