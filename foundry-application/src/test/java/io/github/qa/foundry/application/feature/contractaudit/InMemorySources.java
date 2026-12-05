package io.github.qa.foundry.application.feature.contractaudit;

import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.application.teamcontext.port.InstanceBindings;
import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.contract.port.AuditClock;
import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.teamcontext.api.AuditRuleChoices;
import io.github.qa.foundry.application.teamcontext.port.TeamAuditRules;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryFiles;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.time.Instant;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * In-memory doubles of every gateway the audit reaches: Microcks, the forge,
 * the team folders, the administrator's bindings, the outline reader, the audit
 * store and the clock. The real adapters are proven by the
 * foundry-infrastructure tests and, against Microcks in a container, by the
 * foundry-app integration tests (§11 Tests).
 */
final class InMemorySources
      implements
         MicrocksContracts,
         RepositoryContractFiles,
         RepositoryContracts,
         TeamSetups,
         TeamBindings,
         InstanceBindings,
         ContractOutlines,
         ContractAudits,
         AuditClock,
         TeamAuditRules {
   static final Instant NOW = Instant.parse("2026-12-03T14:02:00Z");
   private static final String BROKEN = "openapi: 3.0.3 # broken";
   private static final String TWICE = "openapi: 3.0.3 # a key written twice";

   private final Map<ApiIdentity, ContractDocument> imported = new LinkedHashMap<>();
   private final Map<ContractLocation, ContractDocument> files = new LinkedHashMap<>();
   private final Map<TeamSpaceId, TeamSetup> setups = new HashMap<>();
   private final Map<TeamSpaceId, List<RepositoryScope>> bindings = new HashMap<>();
   private final Map<ApiIdentity, RepositoryName> importers = new HashMap<>();
   private final Map<String, ContractOutline> outlines = new HashMap<>();
   private final Map<TeamSpaceId, Map<String, ContractAudited>> audits = new HashMap<>();
   private final Map<TeamSpaceId, RepositoryName> repositoriesRead = new HashMap<>();
   private final List<RepositoryName> read = new ArrayList<>();
   private final Map<TeamSpaceId, AuditRuleChoices> rules = new HashMap<>();
   private boolean microcksStopped;

   void importApi(ApiIdentity api, String artifact, String content, ContractOutline outline) {
      imported.put(api, new ContractDocument(artifact, content));
      outlines.put(content, outline);
   }

   void commit(ContractLocation location, String content, ContractOutline outline) {
      files.put(location, new ContractDocument(location.path().value(), content));
      outlines.put(content, outline);
   }

   void setUp(TeamSpaceId teamSpaceId, TeamSetup setup) {
      setups.put(teamSpaceId, setup);
   }

   void bind(TeamSpaceId teamSpaceId, RepositoryScope scope) {
      bindings.computeIfAbsent(teamSpaceId, unbound -> new ArrayList<>()).add(scope);
   }

   /** A contract whose outline fails with an unexpected error. */
   void importBroken(ApiIdentity api, String artifact) {
      imported.put(api, new ContractDocument(artifact, BROKEN));
   }

   /** A contract the outline refuses: a key written twice in one mapping. */
   void importTwice(ApiIdentity api, String artifact) {
      imported.put(api, new ContractDocument(artifact, TWICE));
   }

   /**
    * The team sets this rule at this level in its
    * {@code .foundry/rules/audit.yaml}.
    */
   void setRule(TeamSpaceId teamSpaceId, String rule, String level, int version) {
      AuditRuleChoices chosen = rules.getOrDefault(teamSpaceId, new AuditRuleChoices(version, List.of(), Map.of()));
      Map<String, String> levels = new HashMap<>(chosen.levels());
      levels.put(rule, level);
      rules.put(teamSpaceId, new AuditRuleChoices(version, chosen.sets(), levels));
   }

   /**
    * The team turns on this set of rules in its {@code .foundry/rules/audit.yaml}.
    */
   void enableSet(TeamSpaceId teamSpaceId, String set, int version) {
      AuditRuleChoices chosen = rules.getOrDefault(teamSpaceId, new AuditRuleChoices(version, List.of(), Map.of()));
      List<String> sets = new ArrayList<>(chosen.sets());
      sets.add(set);
      rules.put(teamSpaceId, new AuditRuleChoices(version, sets, chosen.levels()));
   }

   @Override
   public Optional<AuditRuleChoices> read(TeamSpaceId teamSpaceId) {
      return Optional.ofNullable(rules.get(teamSpaceId));
   }

   void unbind(TeamSpaceId teamSpaceId) {
      bindings.remove(teamSpaceId);
   }

   void stopMicrocks() {
      microcksStopped = true;
   }

   List<RepositoryName> repositoriesRead() {
      return List.copyOf(read);
   }

   @Override
   public List<ImportedApi> importedApis() {
      answerIfRunning();
      return imported.keySet().stream()
            .map(api -> new ImportedApi(api, Optional.ofNullable(importers.get(api)).stream().toList(), List.of()))
            .toList();
   }

   @Override
   public Optional<ContractDocument> contractOf(ApiIdentity api) {
      answerIfRunning();
      return Optional.ofNullable(imported.get(api));
   }

   @Override
   public Optional<RepositoryFiles> filesOn(RepositoryBranch branch) {
      read.add(branch.repository());
      return Optional
            .of(new RepositoryFiles(files.keySet().stream().filter(location -> location.branch().equals(branch))
                  .map(location -> location.path().value()).toList(), false));
   }

   @Override
   public Optional<ContractDocument> contractAt(ContractLocation location) {
      read.add(location.branch().repository());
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
   void importFrom(ApiIdentity api, RepositoryName repository) {
      importers.put(api, repository);
   }

   @Override
   public RepositoryOwners owners() {
      return new RepositoryOwners(bindings.entrySet().stream()
            .flatMap(bound -> bound.getValue().stream().map(scope -> new TeamBinding(bound.getKey(), scope))).toList());
   }

   @Override
   public ContractOutline outline(String content) {
      if (TWICE.equals(content)) {
         throw new ContractNotReadable(ContractNotReadable.Reason.DUPLICATE_KEY);
      }
      if (BROKEN.equals(content)) {
         throw new IllegalStateException("The outline of a broken contract fails");
      }
      return outlines.get(content);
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

   @Override
   public Instant now() {
      return NOW;
   }

   private void answerIfRunning() {
      if (microcksStopped) {
         throw new MicrocksUnavailable();
      }
   }
}
