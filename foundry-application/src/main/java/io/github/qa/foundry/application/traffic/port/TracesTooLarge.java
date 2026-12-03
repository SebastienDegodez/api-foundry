package io.github.qa.foundry.application.traffic.port;

/**
 * An OTLP export holding more spans or attributes than its bytes allow (E2.1,
 * §11 Innocuité): refused whole, never read past its bound.
 */
public final class TracesTooLarge extends RuntimeException {
   public TracesTooLarge(String what) {
      super("Too many " + what + " for the bytes of one OTLP export");
   }
}
