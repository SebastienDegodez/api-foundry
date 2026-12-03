package io.github.qa.foundry.domain.contract;

import java.util.List;

/** The marks of a contract, in contract order (E1.18). */
public record ContractMarks(List<ContractMark> values) {
   public ContractMarks {
      values = List.copyOf(values);
   }

   public static ContractMarks none() {
      return new ContractMarks(List.of());
   }

   /** The places of the marks of this kind, in contract order. */
   public List<Location> of(MarkKind kind) {
      return values.stream().filter(mark -> mark.kind() == kind).map(ContractMark::location).toList();
   }
}
