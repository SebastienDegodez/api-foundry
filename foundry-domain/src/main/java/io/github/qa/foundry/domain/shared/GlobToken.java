package io.github.qa.foundry.domain.shared;

/**
 * One step of a {@link FileGlob}: which character it accepts, and whether it
 * may accept any number of them (a wildcard {@code *} or {@code **}) or exactly
 * one.
 */
interface GlobToken {
   boolean accepts(char character);

   boolean repeats();
}
