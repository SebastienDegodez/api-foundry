package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * What one call tells of a divergence besides where it is (E2.9): what the
 * contract declares of its field, and for a value divergence the value it gave,
 * named or withheld.
 */
record FindingDetail(Optional<DeclaredField> declared, Optional<NamedValue> value) {
   static FindingDetail none() {
      return new FindingDetail(Optional.empty(), Optional.empty());
   }

   static FindingDetail declared(boolean required, SchemaSpec schema) {
      return new FindingDetail(Optional.of(new DeclaredField(required, schema)), Optional.empty());
   }

   static FindingDetail valued(DeclaredField declared, NamedValue value) {
      return new FindingDetail(Optional.of(declared), Optional.of(value));
   }
}
