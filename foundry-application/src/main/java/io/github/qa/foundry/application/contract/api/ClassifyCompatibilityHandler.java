package io.github.qa.foundry.application.contract.api;

import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.ContractShapes;
import io.github.qa.foundry.domain.contract.ClassifiedChange;
import io.github.qa.foundry.domain.contract.CompatibilityClassifier;
import io.github.qa.foundry.domain.contract.CompatibilityReport;
import io.github.qa.foundry.domain.contract.ContractVersion;
import io.github.qa.foundry.domain.contract.FactPlace;
import java.util.List;

/**
 * Handles {@link ClassifyCompatibility} (E1.14, E1.12): both texts read into
 * their shapes by the {@link ContractShapes} gateway, compared by
 * {@code diff.classifier v1}. A text whose shape cannot be read or is too large
 * ({@link ContractNotReadable}), or that the classification fails on, gives the
 * compatibility {@code unavailable}, so the preview and the pull request still
 * show what they can. Reads nothing else, records nothing.
 */
public final class ClassifyCompatibilityHandler {
   /**
    * The compatibility of a contract whose shape cannot be read, or would be too
    * large to compare: never a guess, never a refusal of what shows it.
    */
   public static final String UNAVAILABLE = "unavailable";

   private final ContractShapes shapes;

   public ClassifyCompatibilityHandler(ContractShapes shapes) {
      this.shapes = shapes;
   }

   public ContractCompatibility handle(ClassifyCompatibility query) {
      try {
         return classified(
               new CompatibilityClassifier().classify(shapes.shape(query.current()), shapes.shape(query.proposed())));
      } catch (RuntimeException | StackOverflowError unclassified) {
         return new ContractCompatibility(CompatibilityClassifier.ALGORITHM.text(), UNAVAILABLE, "", "", List.of());
      }
   }

   private static ContractCompatibility classified(CompatibilityReport report) {
      return new ContractCompatibility(CompatibilityClassifier.ALGORITHM.text(), report.compatibility().identifier(),
            report.current().text(), report.suggested().map(ContractVersion::text).orElse(""),
            report.changes().values().stream().map(ClassifyCompatibilityHandler::view).toList());
   }

   private static CompatibilityChangeView view(ClassifiedChange classified) {
      FactPlace place = classified.change().fact().place();
      return new CompatibilityChangeView(place.operation(), place.part(), place.location(),
            classified.change().fact().facet().kind().identifier(), classified.change().fact().facet().value(),
            classified.change().sign().identifier(), classified.verdict().identifier());
   }
}
