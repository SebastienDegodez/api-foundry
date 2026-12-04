package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * One divergence as the calls of an operation show it (E2.9): what the contract
 * declares of its field, the calls concerned with their evidence traces, and
 * the values named.
 */
public final class DivergenceTally {
   private final Optional<DeclaredField> declared;
   private final DivergenceCount count = new DivergenceCount();

   DivergenceTally(Optional<DeclaredField> declared) {
      this.declared = declared;
   }

   void add(FindingDetail detail, Optional<String> trace) {
      count.add(detail, trace);
   }

   /** What the contract declares of its field; none for what it does not. */
   public Optional<DeclaredField> declared() {
      return declared;
   }

   /** The calls concerned. */
   public int calls() {
      return count.evidence().calls();
   }

   /**
    * The trace ids of the first calls concerned that have one, in the order
    * received.
    */
   public List<String> evidence() {
      return count.evidence().traces();
   }

   /** The calls concerned whose trace is not listed, or that have none. */
   public int unlistedEvidence() {
      return count.evidence().unlisted();
   }

   /** The values named with their calls, in the order first seen. */
   public List<ValueCount> values() {
      return count.values().named();
   }

   /** The calls of values beyond those named. */
   public int otherValues() {
      return count.values().others();
   }

   /** The calls whose value is withheld. */
   public int withheldValues() {
      return count.values().withheld();
   }
}
