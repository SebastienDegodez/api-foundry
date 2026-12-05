package io.github.qa.foundry.application.feature.apiownership;

import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryFiles;
import io.github.qa.foundry.application.teamcontext.port.InstanceBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * In-memory doubles of what the ownership rule reads: Microcks' imported APIs
 * with the repository of their main artifact's importer and their labels, the
 * administrator's bindings, and the audit store; no team space has a repository
 * of contracts here. The real Microcks importers are read against a Microcks in
 * a container by the foundry-app integration tests (§11 Tests).
 */
final class OwnershipSources
      implements
         MicrocksContracts,
         TeamBindings,
         InstanceBindings,
         TeamSetups,
         RepositoryContractFiles,
         RepositoryContracts,
         ContractAudits {
   private final Map<ApiIdentity, ImportedApi> imported = new LinkedHashMap<>();
   private final List<TeamBinding> bindings = new ArrayList<>();
   private final Map<TeamSpaceId, Map<String, ContractAudited>> audits = new HashMap<>();
   private final Map<TeamSpaceId, RepositoryName> repositoriesRead = new HashMap<>();

   void importApi(ImportedApi api) {
      imported.put(api.api(), api);
   }

   void bind(TeamBinding binding) {
      bindings.add(binding);
   }

   static String content(ApiIdentity api) {
      return "contrat " + api.displayName();
   }

   static String artifact(ApiIdentity api) {
      return api.name().value() + "-" + api.version().value() + ".yaml";
   }

   @Override
   public List<ImportedApi> importedApis() {
      return List.copyOf(imported.values());
   }

   @Override
   public Optional<ContractDocument> contractOf(ApiIdentity api) {
      return Optional.ofNullable(imported.get(api))
            .map(found -> new ContractDocument(artifact(found.api()), content(found.api())));
   }

   @Override
   public BoundRepositories repositoriesOf(TeamSpaceId teamSpaceId) {
      return new BoundRepositories(bindings.stream().filter(binding -> binding.teamSpace().equals(teamSpaceId))
            .map(TeamBinding::scope).toList());
   }

   @Override
   public RepositoryOwners owners() {
      return new RepositoryOwners(bindings);
   }

   @Override
   public SetupState state(TeamSpaceId teamSpaceId) {
      return SetupState.FIRST_LAUNCH;
   }

   @Override
   public Optional<TeamSetup> setup(TeamSpaceId teamSpaceId) {
      return Optional.empty();
   }

   @Override
   public void record(TeamSpaceId teamSpaceId, TeamSetup setup) {
      throw new UnsupportedOperationException("no team space is set up in these scenarios");
   }

   @Override
   public Optional<RepositoryFiles> filesOn(RepositoryBranch branch) {
      return Optional.empty();
   }

   @Override
   public Optional<ContractDocument> contractAt(ContractLocation location) {
      return Optional.empty();
   }

   @Override
   public void replace(TeamSpaceId teamSpaceId, SourceKind source, Optional<RepositoryName> readFrom,
         List<ContractAudited> audited) {
      if (source == SourceKind.GIT) {
         readFrom.ifPresentOrElse(read -> repositoriesRead.put(teamSpaceId, read),
               () -> repositoriesRead.remove(teamSpaceId));
      }
      Map<String, ContractAudited> space = audits.computeIfAbsent(teamSpaceId, empty -> new LinkedHashMap<>());
      space.values().removeIf(previous -> previous.source() == source);
      audited.forEach(audit -> space.put(audit.key(), audit));
   }

   @Override
   public List<ContractAudited> of(TeamSpaceId teamSpaceId) {
      return List.copyOf(audits.getOrDefault(teamSpaceId, Map.of()).values());
   }

   @Override
   public Optional<RepositoryName> readFrom(TeamSpaceId teamSpaceId) {
      return Optional.ofNullable(repositoriesRead.get(teamSpaceId));
   }

   /** The repository an API's importer reads, as a step names it. */
   static Optional<RepositoryName> repository(String named) {
      return Optional.ofNullable(named).filter(name -> !name.isBlank())
            .map(name -> new RepositoryName(io.github.qa.foundry.domain.shared.Forge.GITHUB, name));
   }
}
