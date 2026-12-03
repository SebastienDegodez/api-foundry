package io.github.qa.foundry.domain.design;

import java.util.Arrays;

/**
 * A path as a call observed it, without its query ({@code /orders/C-1042})
 * (E2.8).
 */
public record ObservedPath(String value) {
   private static final String SEPARATOR = "/";

   PathSegments segments() {
      return new PathSegments(Arrays.stream(value.split(SEPARATOR, -1)).map(PathSegment::new).toList());
   }
}
