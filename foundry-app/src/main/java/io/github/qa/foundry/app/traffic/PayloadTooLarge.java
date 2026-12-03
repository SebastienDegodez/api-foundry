package io.github.qa.foundry.app.traffic;

/** A request, or its inflated body, larger than the receiver reads. */
final class PayloadTooLarge extends RuntimeException {
   PayloadTooLarge() {
      super("Payload too large", null, false, false);
   }
}
