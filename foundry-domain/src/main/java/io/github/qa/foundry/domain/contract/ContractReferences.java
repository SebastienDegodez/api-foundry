package io.github.qa.foundry.domain.contract;

import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import java.util.stream.Collectors;
import java.util.Set;

/**
 * Every {@code $ref} a contract writes, in contract order, and the JSON
 * pointers it declares ({@code #/components/schemas/Address}) (E1.9).
 */
public record ContractReferences(List<Reference> written, Set<String> declared) {
   private static final int CLOSE = 2;
   private static final int LONGEST = 256;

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

   /**
    * The one declared pointer of the same kind as this reference whose name is
    * closest to it, at most {@value #CLOSE} letters away
    * ({@code #/components/schemas/Address} for
    * {@code #/components/schemas/Adress}); none when no pointer is that close, or
    * two are equally close. A pointer longer than {@value #LONGEST} characters is
    * never weighed, nor one whose length differs by more than {@value #CLOSE}: the
    * distance of two names is at least the difference of their lengths, and
    * weighing is quadratic in their lengths.
    */
   public Optional<String> closestDeclared(String target) {
      String kind = target.substring(0, target.lastIndexOf('/') + 1);
      Map<Integer, List<String>> byDistance = declared.stream().filter(pointer -> target.length() <= LONGEST)
            .filter(pointer -> Math.abs(pointer.length() - target.length()) <= CLOSE)
            .filter(pointer -> sibling(pointer, kind)).collect(Collectors.groupingBy(
                  pointer -> new SpellingDistance(target, pointer).letters(), TreeMap::new, Collectors.toList()));
      return byDistance.entrySet().stream().findFirst().filter(closest -> closest.getKey() <= CLOSE)
            .filter(closest -> closest.getValue().size() == 1).map(closest -> closest.getValue().getFirst());
   }

   private static boolean sibling(String pointer, String kind) {
      return pointer.startsWith(kind) && pointer.length() > kind.length() && pointer.indexOf('/', kind.length()) < 0;
   }
}
