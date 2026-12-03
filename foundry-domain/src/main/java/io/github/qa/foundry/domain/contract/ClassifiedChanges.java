package io.github.qa.foundry.domain.contract;

import java.util.Comparator;
import java.util.List;

/**
 * The changes of a proposed contract a person reads (E1.14): the most severe
 * first, then removed before added, in the order of the contract.
 */
public record ClassifiedChanges(List<ClassifiedChange> values) {
   private static final Comparator<ClassifiedChange> READING_ORDER = Comparator
         .comparing(ClassifiedChange::verdict, Comparator.reverseOrder())
         .thenComparing(classified -> classified.change().sign());

   public ClassifiedChanges {
      values = values.stream().sorted(READING_ORDER).toList();
   }

   /** The verdict of the worst change; unchanged when there is none. */
   public Compatibility compatibility() {
      return values.stream().map(ClassifiedChange::verdict).reduce(ChangeVerdict::worst).map(Compatibility::of)
            .orElse(Compatibility.UNCHANGED);
   }
}
