package io.github.qa.foundry.application.traffic.port;

/** An OTLP export Foundry cannot read: not an OTLP trace export (E2.1). */
public final class TracesNotReadable extends RuntimeException {
   public TracesNotReadable(Throwable cause) {
      super("Not an OTLP trace export", cause);
   }
}
