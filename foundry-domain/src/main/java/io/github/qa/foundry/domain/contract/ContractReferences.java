package io.github.qa.foundry.domain.contract;

import java.util.List;
import java.util.Set;

/**
 * Every {@code $ref} a contract writes, in contract order, and the JSON
 * pointers it declares ({@code #/components/schemas/Address}) (E1.9).
 */
public record ContractReferences(List<Reference> written, Set<String> declared) {
   public ContractReferences {
      written = List.copyOf(written);
      declared = Set.copyOf(declared);
   }

   /**
    * The local references whose pointer the document does not declare; a reference
    * to another file is not judged, it needs that file.
    */
   public List<Reference> unresolved() {
      return written.stream().filter(Reference::local).filter(reference -> !declared.contains(reference.target()))
            .toList();
   }
}
