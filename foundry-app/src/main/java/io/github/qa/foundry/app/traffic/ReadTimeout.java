package io.github.qa.foundry.app.traffic;

/** A request whose body did not arrive whole within the read timeout. */
final class ReadTimeout extends RuntimeException {
   ReadTimeout() {
      super("Read timeout", null, false, false);
   }
}
