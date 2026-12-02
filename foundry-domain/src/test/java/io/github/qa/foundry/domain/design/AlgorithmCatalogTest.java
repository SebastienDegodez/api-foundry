package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.Optional;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The catalogue's branches no scenario reaches: a technique whose algorithm is
 * not declared, the nominal technique, the declaration order.
 */
class AlgorithmCatalogTest {
   private static final ValueResolution RESOLUTION = ValueResolution.of(new Seed("4211"), ExamplesMode.COMPLETE,
         ValueLanguage.FR, new SeededDrawSource());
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
      assertInstanceOf(NominalExampleDesigner.class, AlgorithmCatalog.of(List.of()).techniqueFor(Technique.NOMINAL));
   }

   @Test
   void designsACatalogueTechniqueWithItsAlgorithm() {
      assertInstanceOf(ConstraintExampleDesigner.class,
            AlgorithmCatalog.of(List.of(BOUNDARIES)).techniqueFor(Technique.BOUNDARY_VALUES));
   }

   @Test
   void refusesTheGherkinTechniqueWhichTheScenariosRun() {
      assertEquals("gherkin", assertThrows(TechniqueNotSupported.class,
            () -> AlgorithmCatalog.of(List.of()).techniqueFor(Technique.GHERKIN)).technique());
   }

   @Test
   void refusesATechniqueWhoseAlgorithmIsNotDeclared() {
      AlgorithmCatalog catalog = AlgorithmCatalog.of(List.of(BOUNDARIES));

      AlgorithmNotFound refusal = assertThrows(AlgorithmNotFound.class,
            () -> catalog.techniqueFor(Technique.EQUIVALENCE_PARTITIONS));

      assertEquals(new AlgorithmRef("equivalence.partitions", 1), refusal.algorithm());
   }

   @Test
   void designsTheDeclaredErrorsAndTheirNegativesWithOneTechnique() {
      AlgorithmCatalog catalog = AlgorithmCatalog.of(List.of());

      assertEquals(new DeclaredErrorDesigner(), catalog.techniqueFor(Technique.DECLARED_ERROR));
      assertEquals(new DeclaredErrorDesigner(), catalog.techniqueFor(Technique.CONSTRAINT_NEGATIVE));
   }

   @Test
   void runsEachSelectedTechniqueOnceInSelectionOrder() {
      ContractOperation operation = new ContractOperation(new OperationKey("DELETE /payments/{id}"),
            new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.empty()), new ResponseSpecs(
                  List.of(new ResponseSpec("204", Optional.empty()), new ResponseSpec("404", Optional.empty())))));
      RestContract contract = new RestContract(ApiIdentity.of("Payment API", "2.1"),
            new ContractPaths(new ContractOperations(List.of(operation)), new UnresolvedReferences(List.of())));

      ExampleDesign design = AlgorithmCatalog.of(List.of(BOUNDARIES)).designerFor(
            List.of(Technique.CONSTRAINT_NEGATIVE, Technique.NOMINAL, Technique.DECLARED_ERROR, Technique.NOMINAL))
            .design(contract, RESOLUTION);

      assertEquals(List.of("declared-error-404", "nominal"), design.examples().stream().map(Example::name).toList());
   }

   @Test
   void runsTheNominalTechniqueThenTheDeclaredErrorsWhenNoneIsSelected() {
      assertEquals(List.of(Technique.NOMINAL, Technique.DECLARED_ERROR), Technique.standard());
   }
}
