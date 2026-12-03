package io.github.qa.foundry.application.traffic.port;

/**
 * An OTLP export holding more spans or attributes than one export may (E2.1,
 * §11 Innocuité): refused whole, never read past its bound.
 */
public final class TracesTooLarge extends RuntimeException {
   public TracesTooLarge(String what, int limit) {
      super("More than " + limit + " " + what + " in one OTLP export");
   }
}
