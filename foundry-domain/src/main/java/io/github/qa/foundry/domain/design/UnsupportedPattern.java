package io.github.qa.foundry.domain.design;

/** A part of a regular expression the pattern generator does not read. */
final class UnsupportedPattern extends RuntimeException {
   UnsupportedPattern() {
      super(null, null, false, false);
   }
}
