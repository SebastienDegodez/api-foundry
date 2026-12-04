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
      declared.forEach(algorithm -> Optional.ofNullable(algorithms.putIfAbsent(algorithm.reference(), algorithm))
            .ifPresent(earlier -> {
               throw new DuplicateAlgorithm(algorithm.reference(), earlier.source(), algorithm.source());
            }));
      return new AlgorithmCatalog(algorithms);
   }

   /** The references of the catalogue, in declaration order. */
   public List<AlgorithmRef> algorithms() {
      return List.copyOf(algorithms.sequencedKeySet());
   }

   /**
    * The designer of the selected techniques, in selection order, each technique
    * once (E1.2); refused with {@link AlgorithmNotFound} when the algorithm of a
    * selected technique is not declared.
    */
   public ExampleDesigner designerFor(List<Technique> techniques) {
      return new ExampleDesigner(techniques.stream().map(this::techniqueFor).distinct().toList());
   }

   /**
    * The technique of a code: a catalogue technique runs its algorithm, the others
    * run none; refused with {@link AlgorithmNotFound} when its algorithm is not
    * declared, with {@link TechniqueNotSupported} for {@code gherkin}, which the
    * scenarios run (E1.3), for {@code traffic}, which the exchanges run (E2.3),
    * and for {@code arazzo}, which the steps of an existing workflow run (E3.8).
    */
   public ExampleTechnique techniqueFor(Technique technique) {
      return switch (technique) {
         case NOMINAL -> new NominalExampleDesigner();
         case DECLARED_ERROR, CONSTRAINT_NEGATIVE -> new DeclaredErrorDesigner();
         case BOUNDARY_VALUES, EQUIVALENCE_PARTITIONS ->
            new ConstraintExampleDesigner(ExampleLabel.of(technique), algorithm(technique.algorithm().orElseThrow()));
         case STATE_TRANSITIONS -> new StateExampleDesigner();
         case GHERKIN, TRAFFIC, ARAZZO -> throw new TechniqueNotSupported(technique.text());
      };
   }

   private DesignAlgorithm algorithm(AlgorithmRef reference) {
      return Optional.ofNullable(algorithms.get(reference)).map(DeclaredAlgorithm::algorithm)
            .orElseThrow(() -> new AlgorithmNotFound(reference));
   }
}
