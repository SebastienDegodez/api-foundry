package io.github.qa.foundry.domain.traffic;

/**
 * How many entries of a recording gave no exchange: no HTTP call (a request the
 * browser cancelled), or a call to a host no contract of the team space is
 * served at (E2.17).
 */
public record IgnoredEntries(int count) {
   public IgnoredEntries plus(long more) {
      return new IgnoredEntries(count + (int) more);
   }
}
