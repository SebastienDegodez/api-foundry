package io.github.qa.foundry.domain.design;

/** Why the design reports an operation. */
public enum DesignNoticeReason {
   /**
    * The operation declares no error response: no error example is invented
    * (E1.2).
    */
   NO_DECLARED_ERROR_RESPONSE("NoDeclaredErrorResponse");

   private final String text;

   DesignNoticeReason(String text) {
      this.text = text;
   }

   /** The reason as the published language and the message files name it. */
   public String text() {
      return text;
   }
}
