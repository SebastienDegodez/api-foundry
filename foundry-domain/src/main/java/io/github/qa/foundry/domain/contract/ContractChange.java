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
    * parameter, a body, a property or an alternative removed or added with the
    * facts under it, an enumeration with its values, a type with the fact that the
    * value is typed, of the same sign; an unresolved reference with the shape it
    * gives, of either sign, but for a required flag that breaks on its own (a
    * reference resolved to a shape that requires a request field is listed with
    * that field).
    */
   public boolean holds(ContractChange other) {
      FacetKind kind = fact.facet().kind();
      FacetKind otherKind = other.fact.facet().kind();
      boolean atItsPlace = fact.place().equals(other.fact.place());
      return !equals(other) && (sign == other.sign || kind.holdsEitherSign()) && kind.holds(otherKind)
            && (!atItsPlace || kind.holdsAtItsPlace(otherKind)) && fact.place().encloses(other.fact.place())
            && !(kind.holdsEitherSign() && otherKind == FacetKind.REQUIRED
                  && other.verdict() == ChangeVerdict.BREAKING);
   }
}
