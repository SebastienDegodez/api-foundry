package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.application.contract.api.ClassifyCompatibility;
import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.CompatibilityChangeView;
import io.github.qa.foundry.application.contract.api.ContractCompatibility;
import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.application.contract.query.ContractSourceList.ContractSourcesView;
import io.github.qa.foundry.application.contract.query.ContractSourceList.SourceView;
import io.github.qa.foundry.application.design.api.ListTeamContracts;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.api.TeamContract;
import io.github.qa.foundry.application.design.api.TeamContracts;
import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySource;
import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySourceHandler;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Handles {@link ListContractSources} (E2.4): the live contracts of the team
 * space ({@code ListTeamContracts}) it owns or shares (§11 Isolation, API
 * ownership rule), paired by the name of their API, the copy in the source the
 * team designates primary ({@code RetrievePrimarySource}) being primary when
 * both sources hold it, the other secondary and compared with it by
 * {@code diff.classifier v1}. A contract Foundry cannot outline is left out.
 * Reads only: nothing is written anywhere, the secondary is never changed.
 */
public final class ListContractSourcesHandler {
   private final ListTeamContractsHandler contracts;
   private final ContractOutlines outlines;
   private final RetrievePrimarySourceHandler primary;
   private final ClassifyCompatibilityHandler classify;

   public ListContractSourcesHandler(ListTeamContractsHandler contracts, ContractOutlines outlines,
         RetrievePrimarySourceHandler primary, ClassifyCompatibilityHandler classify) {
      this.contracts = contracts;
      this.outlines = outlines;
      this.primary = primary;
      this.classify = classify;
   }

   public ContractSourceList handle(ListContractSources query) {
      TeamSpaceId teamSpaceId = query.teamSpaceId();
      TeamContracts listed = contracts.handle(new ListTeamContracts(teamSpaceId));
      String designated = primary.handle(new RetrievePrimarySource(teamSpaceId)).identifier();
      Map<String, Map<String, Copy>> byName = new LinkedHashMap<>();
      listed.contracts().stream().filter(contract -> contract.owner().admits(teamSpaceId))
            .flatMap(contract -> outlined(contract).stream())
            .forEach(copy -> byName.computeIfAbsent(copy.api().name().value(), name -> new LinkedHashMap<>())
                  .putIfAbsent(copy.contract().source(), copy));
      return new ContractSourceList(byName.values().stream().map(copies -> view(copies, designated)).toList(),
            listed.unreached());
   }

   private Optional<Copy> outlined(TeamContract contract) {
      try {
         return Optional.of(new Copy(contract, outlines.outline(contract.content()).api()));
      } catch (RuntimeException notOutlined) {
         return Optional.empty();
      }
   }

   /**
    * The row of one API name: the copy in the designated source primary when both
    * hold it, the only copy otherwise.
    */
   private ContractSourcesView view(Map<String, Copy> copies, String designated) {
      Copy first = copies.values().iterator().next();
      Copy primaryCopy = copies.getOrDefault(designated, first);
      Optional<Copy> secondary = copies.values().stream().filter(copy -> copy != primaryCopy).findFirst();
      ContractSourcesView unpaired = new ContractSourcesView(primaryCopy.api().name().value(),
            primaryCopy.api().version().value(), primaryCopy.view(), Optional.empty(), ContractSourceList.NOT_COMPARED,
            0);
      return secondary.map(other -> compared(primaryCopy, other)).orElse(unpaired);
   }

   private ContractSourcesView compared(Copy primaryCopy, Copy secondary) {
      ContractCompatibility compatibility = classify
            .handle(new ClassifyCompatibility(primaryCopy.contract().content(), secondary.contract().content()));
      long operations = compatibility.changes().stream().map(CompatibilityChangeView::operation).distinct().count();
      String comparison = Stream.of(compatibility.compatibility())
            .filter(classified -> !classified.equals(ClassifyCompatibilityHandler.UNAVAILABLE))
            .map(classified -> operations == 0 ? ContractSourceList.IN_SYNC : ContractSourceList.DIFFERS).findFirst()
            .orElse(ContractSourceList.NOT_COMPARED);
      return new ContractSourcesView(primaryCopy.api().name().value(), primaryCopy.api().version().value(),
            primaryCopy.view(), Optional.of(secondary.view()), comparison, (int) operations);
   }

   /** One copy of a contract and the API its outline names. */
   private record Copy(TeamContract contract, ApiIdentity api) {
      SourceView view() {
         return new SourceView(contract.source(), contract.artifact(), contract.source() + ":" + contract.artifact());
      }
   }
}
