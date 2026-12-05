package io.github.qa.foundry.application.design.query;

import java.util.List;

/**
 * Read Model of the algorithm catalogue (E1.12), zone 2 of the Context screen:
 * the eight algorithms Foundry brings, then those a company added, each with
 * its version and its state, and the names of the team's
 * {@code disabledAlgorithms} that switch nothing off, with why.
 */
public record AlgorithmList(List<AlgorithmRow> algorithms, List<IgnoredSwitch> ignored) {
   public AlgorithmList {
      algorithms = List.copyOf(algorithms);
      ignored = List.copyOf(ignored);
   }

   /** The state of an algorithm for the team space. */
   public enum AlgorithmState {
      /** A technique the team keeps on. */
      ON,
      /** A technique the team switched off: it runs no more. */
      OFF,
      /** An algorithm no technique selects: it runs whatever the team writes. */
      ALWAYS_ON
   }

   /** Why a name of {@code disabledAlgorithms} changes nothing. */
   public enum IgnoredReason {
      /** No algorithm of the catalogue has that identifier. */
      UNKNOWN,
      /** The algorithm has no technique to switch off. */
      ALWAYS_ON
   }

   /** One algorithm: {@code boundary.values}, its version, and its state. */
   public record AlgorithmRow(String algorithm, int version, AlgorithmState state) {
   }

   /** A name of {@code disabledAlgorithms} that switches nothing off. */
   public record IgnoredSwitch(String name, IgnoredReason reason) {
   }
}
