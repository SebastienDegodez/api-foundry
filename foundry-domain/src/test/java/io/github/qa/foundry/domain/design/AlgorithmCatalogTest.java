package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The catalogue's branches no scenario reaches: a technique whose algorithm is
 * not declared, the nominal technique, the declaration order.
 */
class AlgorithmCatalogTest {
   private static final DeclaredAlgorithm BOUNDARIES = new DeclaredAlgorithm(new BoundaryValuesV1(),
         new AlgorithmSource("built-in boundaries"));
   private static final DeclaredAlgorithm PARTITIONS = new DeclaredAlgorithm(new EquivalencePartitionsV1(),
         new AlgorithmSource("built-in partitions"));

   @Test
   void keepsTheDeclarationOrder() {
      assertEquals(List.of(new AlgorithmRef("equivalence.partitions", 1), new AlgorithmRef("boundary.values", 1)),
            AlgorithmCatalog.of(List.of(PARTITIONS, BOUNDARIES)).algorithms());
   }

   @Test
   void refusesASecondAlgorithmOfTheSameReferenceNamingBothSources() {
      DeclaredAlgorithm plugin = new DeclaredAlgorithm(new EquivalencePartitionsV1(), new AlgorithmSource("plugin"));

      DuplicateAlgorithm refusal = assertThrows(DuplicateAlgorithm.class,
            () -> AlgorithmCatalog.of(List.of(BOUNDARIES, PARTITIONS, plugin)));

      assertEquals(List.of("equivalence.partitions v1", "built-in partitions", "plugin"),
            List.of(refusal.algorithm().text(), refusal.firstSource().name(), refusal.secondSource().name()));
   }

   @Test
   void designsTheNominalTechniqueWithoutCatalogueAlgorithm() {
      assertInstanceOf(NominalExampleDesigner.class, AlgorithmCatalog.of(List.of()).designerFor(Technique.NOMINAL));
   }

   @Test
   void designsACatalogueTechniqueWithItsAlgorithm() {
      assertInstanceOf(ConstraintExampleDesigner.class,
            AlgorithmCatalog.of(List.of(BOUNDARIES)).designerFor(Technique.BOUNDARY_VALUES));
   }

   @Test
   void refusesATechniqueWhoseAlgorithmIsNotDeclared() {
      AlgorithmCatalog catalog = AlgorithmCatalog.of(List.of(BOUNDARIES));

      AlgorithmNotFound refusal = assertThrows(AlgorithmNotFound.class,
            () -> catalog.designerFor(Technique.EQUIVALENCE_PARTITIONS));

      assertEquals(new AlgorithmRef("equivalence.partitions", 1), refusal.algorithm());
   }
}
