package io.github.qa.foundry.domain.shared;

import java.util.List;

/**
 * The algorithms a team switched off in its {@code .foundry/config.yaml}, by
 * identifier, in the order it writes them, each once (E1.12). An identifier
 * switches off every version of the algorithm. Shared kernel: Team context
 * reads it, Test design applies it.
 */
public final class DisabledAlgorithms {
   private final List<AlgorithmName> names;

   private DisabledAlgorithms(List<AlgorithmName> names) {
      this.names = names;
   }

   /** Nothing switched off. */
   public static DisabledAlgorithms none() {
      return new DisabledAlgorithms(List.of());
   }

   /**
    * The identifiers as written; a blank one is ignored, a repeated one kept once.
    */
   public static DisabledAlgorithms of(List<String> written) {
      return new DisabledAlgorithms(written.stream().filter(text -> text != null && !text.isBlank())
            .map(AlgorithmName::new).distinct().toList());
   }

   /** The identifiers, in the order the team wrote them. */
   public List<AlgorithmName> names() {
      return names;
   }

   /** Whether the team switched this algorithm off. */
   public boolean disables(AlgorithmRef reference) {
      return names.stream().anyMatch(name -> name.names(reference));
   }
}
