package io.github.qa.foundry.domain.design;

import java.util.Comparator;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The path templates of a team space's contracts, in contract order, each named
 * after its contract (E2.8). A template that is not a valid path pattern is
 * left out.
 */
public final class ContractPathTemplates {
   private final List<PathPattern> templates;

   private ContractPathTemplates(List<PathPattern> templates) {
      this.templates = List.copyOf(templates);
   }

   /** The path templates of these contracts, the first contract's first. */
   public static ContractPathTemplates of(List<RestContract> contracts) {
      return new ContractPathTemplates(contracts.stream().flatMap(ContractPathTemplates::templatesOf).toList());
   }

   private static Stream<PathPattern> templatesOf(RestContract contract) {
      return contract.operationKeys().stream().map(key -> key.value().substring(key.value().indexOf(' ') + 1))
            .distinct().flatMap(path -> parsed(path, NamingOrigin.contract(contract.api())).stream());
   }

   private static Optional<PathPattern> parsed(String path, NamingOrigin origin) {
      try {
         return Optional.of(PathPattern.parse(path, origin));
      } catch (PathPatternInvalid notAPattern) {
         return Optional.empty();
      }
   }

   /**
    * The template that fits the path: an exact one first, then the one with the
    * fewest parameters, then the first.
    */
   Optional<PathPattern> fitting(ObservedPath path) {
      return templates.stream().filter(template -> template.fits(path))
            .min(Comparator.comparingInt(PathPattern::namedCount));
   }
}
