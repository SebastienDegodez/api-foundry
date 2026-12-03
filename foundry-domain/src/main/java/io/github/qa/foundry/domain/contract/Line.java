package io.github.qa.foundry.domain.contract;

/**
 * The line of a contract's text where a site starts, from 1 (E1.19): what a
 * SARIF report points a code review tool to.
 */
public record Line(int number) {
   public Line {
      if (number < 1) {
         throw new IllegalArgumentException("A line starts at 1: " + number);
      }
   }
}
