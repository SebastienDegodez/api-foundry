package io.github.qa.foundry.domain.contract;

/**
 * Where something is written in a contract (E1.9, E1.19): its site and the line
 * where that site starts.
 */
public record Location(Site site, Line line) {
   public static Location of(Site site, int line) {
      return new Location(site, new Line(line));
   }
}
