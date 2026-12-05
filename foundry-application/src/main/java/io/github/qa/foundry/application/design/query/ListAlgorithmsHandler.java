package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.query.AlgorithmList.AlgorithmRow;
import io.github.qa.foundry.application.design.query.AlgorithmList.AlgorithmState;
import io.github.qa.foundry.application.design.query.AlgorithmList.IgnoredReason;
import io.github.qa.foundry.application.design.query.AlgorithmList.IgnoredSwitch;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithms;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithmsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.BuiltInAlgorithms;
import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.shared.AlgorithmName;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.DisabledAlgorithms;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Handles {@link ListAlgorithms}: the eight algorithms Foundry brings, then
 * those the catalogue loaded when Foundry started adds, each on unless the team
 * space's own configuration switched its identifier off (E1.12, §11 Isolation).
 * Only the algorithms of the techniques a person selects can be switched off;
 * the others are always on, and a name that switches nothing off is reported,
 * not ignored. It changes nothing.
 */
public final class ListAlgorithmsHandler {
   private final AlgorithmCatalog catalog;
   private final RetrieveDisabledAlgorithmsHandler disabled;

   public ListAlgorithmsHandler(AlgorithmCatalog catalog, RetrieveDisabledAlgorithmsHandler disabled) {
      this.catalog = catalog;
      this.disabled = disabled;
   }

   public AlgorithmList handle(ListAlgorithms query) {
      DisabledAlgorithms off = disabled.handle(new RetrieveDisabledAlgorithms(query.teamSpaceId()));
      List<AlgorithmRef> references = Stream.concat(BuiltInAlgorithms.references().stream(),
            catalog.algorithms().stream().filter(reference -> !BuiltInAlgorithms.references().contains(reference)))
            .toList();
      return new AlgorithmList(references.stream().map(reference -> row(reference, off)).toList(),
            off.names().stream().flatMap(name -> ignored(name, references).stream()).toList());
   }

   private static AlgorithmRow row(AlgorithmRef reference, DisabledAlgorithms off) {
      return new AlgorithmRow(reference.id(), reference.version(), state(reference, off));
   }

   private static AlgorithmState state(AlgorithmRef reference, DisabledAlgorithms off) {
      if (!Technique.switchableAlgorithms().contains(reference)) {
         return AlgorithmState.ALWAYS_ON;
      }
      return off.disables(reference) ? AlgorithmState.OFF : AlgorithmState.ON;
   }

   private static Optional<IgnoredSwitch> ignored(AlgorithmName name, List<AlgorithmRef> references) {
      List<AlgorithmRef> named = references.stream().filter(name::names).toList();
      if (named.isEmpty()) {
         return java.util.Optional.of(new IgnoredSwitch(name.value(), IgnoredReason.UNKNOWN));
      }
      boolean switchable = named.stream().anyMatch(Technique.switchableAlgorithms()::contains);
      return switchable
            ? java.util.Optional.empty()
            : java.util.Optional.of(new IgnoredSwitch(name.value(), IgnoredReason.ALWAYS_ON));
   }
}
