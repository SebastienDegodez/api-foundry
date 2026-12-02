package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a delivery other than {@code pull-requests} or {@code zip} (E5.6):
 * names the value read; the entry point picks the message.
 */
public final class DeliveryChannelNotSupported extends RuntimeException {
   private final String value;

   public DeliveryChannelNotSupported(String value) {
      super("DeliveryChannelNotSupported");
      this.value = value;
   }

   public String value() {
      return value;
   }
}
