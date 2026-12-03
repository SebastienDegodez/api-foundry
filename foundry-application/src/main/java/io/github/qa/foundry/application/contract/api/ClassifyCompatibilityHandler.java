package io.github.qa.foundry.application.contract.api;

import io.github.qa.foundry.application.contract.port.ContractShapes;
import io.github.qa.foundry.domain.contract.ClassifiedChange;
import io.github.qa.foundry.domain.contract.CompatibilityClassifier;
import io.github.qa.foundry.domain.contract.CompatibilityReport;
import io.github.qa.foundry.domain.contract.ContractVersion;
import io.github.qa.foundry.domain.contract.FactPlace;

/**
 * Handles {@link ClassifyCompatibility} (E1.14, E1.12): both texts read into
 * their shapes by the {@link ContractShapes} gateway, compared by
 * {@code diff.classifier v1}. Reads nothing else, records nothing.
 */
public final class ClassifyCompatibilityHandler {
   private final ContractShapes shapes;

   public ClassifyCompatibilityHandler(ContractShapes shapes) {
      this.shapes = shapes;
   }

   public ContractCompatibility handle(ClassifyCompatibility query) {
      CompatibilityReport report = new CompatibilityClassifier().classify(shapes.shape(query.current()),
            shapes.shape(query.proposed()));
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
