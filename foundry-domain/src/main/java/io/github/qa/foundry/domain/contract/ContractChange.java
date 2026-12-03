package io.github.qa.foundry.domain.contract;

/**
 * One difference between a contract and the one proposed to replace it (E1.14):
 * a fact of its shape removed or added.
 */
public record ContractChange(ShapeFact fact, ChangeSign sign) {
   /** Its verdict by the table of {@code diff.classifier v1}, alone. */
   public ChangeVerdict verdict() {
      return fact.facet().kind().verdict(fact.place().flow(), sign);
   }

   /**
    * Whether this change holds the other one: an operation, a response, a
    * parameter or a property removed or added with the facts under it, of the same
    * sign.
    */
   public boolean holds(ContractChange other) {
      return !equals(other) && sign == other.sign && fact.facet().kind().holds()
            && fact.place().encloses(other.fact.place());
   }

   /** Whether the other change sits at the same place as this one. */
   public boolean beside(ContractChange other) {
      return fact.place().equals(other.fact.place());
   }
}
