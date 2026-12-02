package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * The versioned algorithms Foundry runs, built once at start-up and never
 * changed while it runs (E1.12): no two share an identifier and a version (PRD
 * §8).
 */
public final class AlgorithmCatalog {
   private final SequencedMap<AlgorithmRef, DeclaredAlgorithm> algorithms;

   private AlgorithmCatalog(SequencedMap<AlgorithmRef, DeclaredAlgorithm> algorithms) {
      this.algorithms = algorithms;
   }

   /**
    * The catalogue of the declared algorithms; refused with
    * {@link DuplicateAlgorithm}, naming both sources, when two share a reference.
    */
   public static AlgorithmCatalog of(List<DeclaredAlgorithm> declared) {
      SequencedMap<AlgorithmRef, DeclaredAlgorithm> algorithms = new LinkedHashMap<>();
      declared.forEach(
            algorithm -> Optional.ofNullable(algorithms.putIfAbsent(algorithm.ref(), algorithm)).ifPresent(earlier -> {
               throw new DuplicateAlgorithm(algorithm.ref(), earlier.source(), algorithm.source());
            }));
      return new AlgorithmCatalog(algorithms);
   }

   /** The references of the catalogue, in declaration order. */
   public List<AlgorithmRef> algorithms() {
      return List.copyOf(algorithms.sequencedKeySet());
   }

   /**
    * The designer of a technique: its catalogue algorithm's, or the nominal one
    * for a technique that runs none; refused with {@link AlgorithmNotFound} when
    * its algorithm is not declared.
    */
   public ExampleDesigner designerFor(Technique technique) {
      return technique.algorithm()
            .<ExampleDesigner>map(ref -> new ConstraintExampleDesigner(ExampleLabel.of(technique), algorithm(ref)))
            .orElseGet(NominalExampleDesigner::new);
   }

   private DesignAlgorithm algorithm(AlgorithmRef ref) {
      return Optional.ofNullable(algorithms.get(ref)).map(DeclaredAlgorithm::algorithm)
            .orElseThrow(() -> new AlgorithmNotFound(ref));
   }
}
