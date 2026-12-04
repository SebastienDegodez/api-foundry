package io.github.qa.foundry.application.traffic.port;

/**
 * A file Foundry cannot read as a HAR: not JSON, no {@code log.entries}, nested
 * too deep, a compressed stream broken (E2.17). Its message never quotes the
 * file.
 */
public final class RecordingNotReadable extends RuntimeException {
   public RecordingNotReadable(Throwable cause) {
      super("Not a HAR file", cause, false, false);
   }
}
