package io.github.qa.foundry.application.feature.trafficreception;

import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.application.teamcontext.port.InstanceBindings;
import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryFiles;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * In-memory doubles of the contract sources of a team space: Microcks, the
 * forge, the team setups and the administrator's bindings. The real adapters
 * are proven by the foundry-infrastructure tests and, against Microcks in a
 * container, by the foundry-app integration tests (§11 Tests).
 */
public final class InMemoryContracts
      implements
         MicrocksContracts,
         RepositoryContractFiles,
         RepositoryContracts,
         TeamSetups,
         TeamBindings,
         InstanceBindings {
   private final Map<ApiIdentity, ContractDocument> imported = new LinkedHashMap<>();
   private final Map<ContractLocation, ContractDocument> files = new LinkedHashMap<>();
   private final Map<TeamSpaceId, TeamSetup> setups = new HashMap<>();
   private final Map<TeamSpaceId, List<RepositoryScope>> bindings = new HashMap<>();
   private final Map<ApiIdentity, RepositoryName> importers = new HashMap<>();
   private boolean microcksDown;

   public void importApi(ApiIdentity api, ContractDocument document) {
      imported.put(api, document);
   }

   void commit(ContractLocation location, ContractDocument document) {
      files.put(location, document);
   }

   void setUp(TeamSpaceId teamSpaceId, TeamSetup setup) {
      setups.put(teamSpaceId, setup);
   }

   public void bind(TeamSpaceId teamSpaceId, RepositoryScope scope) {
      bindings.computeIfAbsent(teamSpaceId, unbound -> new ArrayList<>()).add(scope);
   }

   /** Microcks no longer answers: every read of its APIs fails. */
   public void stopMicrocks() {
      microcksDown = true;
   }

   @Override
   public List<ImportedApi> importedApis() {
      if (microcksDown) {
         throw new MicrocksUnavailable();
      }
      return imported.keySet().stream()
            .map(api -> new ImportedApi(api, Optional.ofNullable(importers.get(api)).stream().toList(), List.of()))
            .toList();
   }

   @Override
   public Optional<ContractDocument> contractOf(ApiIdentity api) {
      return Optional.ofNullable(imported.get(api));
   }

   @Override
   public Optional<RepositoryFiles> filesOn(RepositoryBranch branch) {
      return Optional
            .of(new RepositoryFiles(files.keySet().stream().filter(location -> location.branch().equals(branch))
                  .map(location -> location.path().value()).toList(), false));
   }

   @Override
   public Optional<ContractDocument> contractAt(ContractLocation location) {
      return Optional.ofNullable(files.get(location));
   }

   @Override
   public SetupState state(TeamSpaceId teamSpaceId) {
      return setups.containsKey(teamSpaceId) ? SetupState.SET_UP : SetupState.FIRST_LAUNCH;
   }

   @Override
   public Optional<TeamSetup> setup(TeamSpaceId teamSpaceId) {
      return Optional.ofNullable(setups.get(teamSpaceId));
   }

   @Override
   public void record(TeamSpaceId teamSpaceId, TeamSetup setup) {
      setups.put(teamSpaceId, setup);
   }

   @Override
   public BoundRepositories repositoriesOf(TeamSpaceId teamSpaceId) {
      return new BoundRepositories(bindings.getOrDefault(teamSpaceId, List.of()));
   }

   /** The API's main artifact is imported into Microcks from this repository. */
   public void importFrom(ApiIdentity api, RepositoryName repository) {
      importers.put(api, repository);
   }

   @Override
   public RepositoryOwners owners() {
      return new RepositoryOwners(bindings.entrySet().stream()
            .flatMap(bound -> bound.getValue().stream().map(scope -> new TeamBinding(bound.getKey(), scope))).toList());
   }
}
