package io.github.qa.foundry.application.feature.contractcorrection;

import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.application.teamcontext.port.InstanceBindings;
import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.contract.port.AuditClock;
import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.application.contract.port.ContractEditor;
import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.ContractShapes;
import io.github.qa.foundry.application.contract.port.EditedContract;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryFiles;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamRepositories;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractShape;
import io.github.qa.foundry.domain.contract.ContractVersion;
import io.github.qa.foundry.domain.contract.ShapeFacts;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.net.URI;
import java.time.Instant;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * In-memory doubles of every gateway a contract correction reaches: Microcks,
 * the forge's files, the team folders, the administrator's bindings and the
 * team's allowed repositories, the outline reader, the audit store and clock,
 * the YAML editor, the shape reader, and the forge that opens pull requests.
 * The editor answers the revised text a scenario registers for a content and
 * records the edits it is given; any other content comes back unchanged with
 * every edit refused. The shape reader answers the shape a scenario registers
 * for a content, an empty one otherwise. The real editor is proven line by line
 * by the foundry-infrastructure tests; the forges and Microcks by the
 * foundry-app integration tests (§11 Tests).
 */
public final class CorrectionSources
      implements
         MicrocksContracts,
         RepositoryContractFiles,
         RepositoryContracts,
         TeamSetups,
         TeamBindings,
         InstanceBindings,
         TeamRepositories,
         ContractOutlines,
         ContractAudits,
         AuditClock,
         ContractEditor,
         ContractShapes,
         PullRequestForge {
   static final Instant NOW = Instant.parse("2026-12-03T14:02:00Z");

   private final Map<ApiIdentity, ContractDocument> imported = new LinkedHashMap<>();
   private final Map<ContractLocation, ContractDocument> files = new LinkedHashMap<>();
   private final Map<TeamSpaceId, TeamSetup> setups = new HashMap<>();
   private final Map<TeamSpaceId, List<RepositoryScope>> bindings = new HashMap<>();
   private final Map<ApiIdentity, RepositoryName> importers = new HashMap<>();
   private final Map<ApiIdentity, List<String>> labels = new HashMap<>();
   private final Map<TeamSpaceId, List<RepositoryName>> allowed = new HashMap<>();
   private final Map<String, ContractOutline> outlines = new HashMap<>();
   private final Map<String, String> revisions = new HashMap<>();
   private final Map<String, ContractShape> shapes = new HashMap<>();
   private final List<String> unreadable = new ArrayList<>();
   private final Map<TeamSpaceId, Map<String, ContractAudited>> audits = new HashMap<>();
   private final Map<TeamSpaceId, RepositoryName> repositoriesRead = new HashMap<>();
   private final List<RepositoryName> read = new ArrayList<>();
   private final List<List<ContractEdit>> edits = new ArrayList<>();
   private final List<PullRequestDelivery> opened = new ArrayList<>();
   private boolean microcksDown;

   /** Microcks stops answering: its imported APIs cannot be read. */
   public void stopMicrocks() {
      microcksDown = true;
   }

   public void importApi(ApiIdentity api, String artifact, String content, ContractOutline outline) {
      imported.put(api, new ContractDocument(artifact, content));
      outlines.put(content, outline);
   }

   public void commit(ContractLocation location, String content, ContractOutline outline) {
      files.put(location, new ContractDocument(location.path().value(), content));
      outlines.put(content, outline);
   }

   public void delete(ContractLocation location) {
      files.remove(location);
   }

   /** The text the editor answers for this content. */
   public void revise(String content, String revised) {
      revisions.put(content, revised);
   }

   /** A content the shape reader cannot read. */
   public void unreadable(String content) {
      unreadable.add(content);
   }

   /** The shape the shape reader answers for this content. */
   public void shape(String content, ContractShape shape) {
      shapes.put(content, shape);
   }

   public void setUp(TeamSpaceId teamSpaceId, TeamSetup setup) {
      setups.put(teamSpaceId, setup);
   }

   public void bind(TeamSpaceId teamSpaceId, RepositoryScope scope) {
      bindings.computeIfAbsent(teamSpaceId, unbound -> new ArrayList<>()).add(scope);
   }

   public void allow(TeamSpaceId teamSpaceId, RepositoryName repository) {
      allowed.computeIfAbsent(teamSpaceId, none -> new ArrayList<>()).add(repository);
   }

   public void disallow(TeamSpaceId teamSpaceId) {
      allowed.remove(teamSpaceId);
   }

   public List<RepositoryName> repositoriesRead() {
      return List.copyOf(read);
   }

   public List<List<ContractEdit>> edits() {
      return List.copyOf(edits);
   }

   public List<PullRequestDelivery> opened() {
      return List.copyOf(opened);
   }

   @Override
   public List<ImportedApi> importedApis() {
      if (microcksDown) {
         throw new MicrocksUnavailable();
      }
      return imported
            .keySet().stream().map(api -> new ImportedApi(api,
                  Optional.ofNullable(importers.get(api)).stream().toList(), labels.getOrDefault(api, List.of())))
            .toList();
   }

   @Override
   public Optional<ContractDocument> contractOf(ApiIdentity api) {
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

   /**
    * A label of the API, {@code key=value}, as its APIMetadata sets it in
    * Microcks.
    */
   public void label(ApiIdentity api, String label) {
      labels.computeIfAbsent(api, none -> new ArrayList<>()).add(label);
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

   @Override
   public AllowedRepositories repositories(TeamSpaceId teamSpaceId) {
      return new AllowedRepositories(allowed.getOrDefault(teamSpaceId, List.of()));
   }

   @Override
   public ContractOutline outline(String content) {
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

   @Override
   public EditedContract edit(String content, List<ContractEdit> given) {
      edits.add(List.copyOf(given));
      return Optional.ofNullable(revisions.get(content)).map(revised -> new EditedContract(revised, List.of()))
            .orElseGet(() -> new EditedContract(content, given));
   }

   @Override
   public ContractShape shape(String content) {
      if (unreadable.contains(content)) {
         throw new ContractNotReadable(ContractNotReadable.Reason.TOO_LARGE);
      }
      return shapes.getOrDefault(content, new ContractShape(new ContractVersion(""), new ShapeFacts(List.of())));
   }

   @Override
   public OpenedPullRequest open(PullRequestDelivery delivery) {
      opened.add(delivery);
      return new OpenedPullRequest(
            URI.create("https://github.com/" + delivery.base().repository().value() + "/pull/" + opened.size()),
            delivery.branch());
   }
}
