package io.github.qa.foundry.domain.design;

import java.util.List;

/** The parameters an operation declares, its path item's included. */
public record DeclaredParameters(List<DeclaredParameter> parameters) {
   public DeclaredParameters {
      parameters = List.copyOf(parameters);
   }
}
