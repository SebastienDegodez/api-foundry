package io.github.qa.foundry.application.design.query;

import java.util.List;

/**
 * Read Model of the algorithm catalogue (E1.12), zone 2 of the Context screen:
 * each declared algorithm in declaration order, with its version and whether
 * the team space keeps it on.
 */
public record AlgorithmList(List<AlgorithmRow> algorithms) {
   public AlgorithmList {
      algorithms = List.copyOf(algorithms);
   }

   /** One algorithm: {@code boundary.values}, its version, and its state. */
   public record AlgorithmRow(String algorithm, int version, boolean enabled) {
   }
}
