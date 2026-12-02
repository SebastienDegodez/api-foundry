package io.github.qa.foundry.domain.design;

/** Why the design reports an operation. */
public enum DesignNoticeReason {
   /**
    * The operation declares no error response: no error example is invented
    * (E1.2).
    */
   NO_DECLARED_ERROR_RESPONSE("NoDeclaredErrorResponse"),
   /**
    * The operation's request offers a stream ({@code stream}) that no response
    * describes ({@code text/event-stream}): no streaming example is invented
    * (E1.4).
    */
   STREAMING_NOT_DESCRIBED("StreamingNotDescribed");

   private final String text;

   DesignNoticeReason(String text) {
      this.text = text;
   }

   /** The reason as the published language and the message files name it. */
   public String text() {
      return text;
   }
}
