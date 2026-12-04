package io.github.qa.foundry.infrastructure.filesystem;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ArrayNode;
import com.fasterxml.jackson.databind.node.ObjectNode;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import com.fasterxml.jackson.dataformat.yaml.YAMLGenerator;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.MicrocksLink;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import io.github.qa.foundry.domain.teamcontext.TeamSpaceConfiguredInRepository;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.LinkOption;
import java.nio.file.Path;
import java.nio.file.StandardCopyOption;
import java.nio.file.StandardOpenOption;
import java.util.Collections;
import java.util.Iterator;
import java.util.Map;
import java.util.Optional;
import java.util.concurrent.ConcurrentHashMap;
import java.util.stream.StreamSupport;

/**
 * The first launch of each team space in its own {@code .foundry/} folder under
 * one directory (E5.6, PRD §10): the key {@code setup} of {@code config.yaml}
 * holds its choices ({@code contracts}, {@code delivery}, {@code microcks},
 * {@code traffic: skipped}, {@code ai: none}). Recording them also allows the
 * repository of the contracts under {@code repositories}, replacing the one a
 * previous first launch allowed, and writes a seed, the team space's name, when
 * there is none, so that the space generates at once (E1.7). Every other key is
 * kept. Microcks skipped, a {@code mappings.yaml} with an empty {@code traffic}
 * section is created when the folder has none: without Microcks, flows reach
 * their contract by {@code service.name} or by that file (§14).
 * <p>
 * Isolation (§11): a {@code config.yaml} or {@code .foundry} folder that is a
 * link, or whose real path leaves {@code <directory>/<team space>/}, is never
 * read nor written through: the space reads as configured in its repository.
 * Each write goes to a temporary file of the same folder, moved over the old
 * one atomically, one team space at a time; an empty or unreadable
 * {@code config.yaml} (a torn write) reads as a first launch. Anti-Corruption
 * Layer: no YAML or file-system type leaves it.
 */
public final class FileSystemTeamSetups implements TeamSetups {
   private static final String SETUP = "setup";
   private static final String SKIPPED = "skipped";
   private static final String REPOSITORIES = "repositories";
   private static final String MAPPINGS = """
         # Flow -> contract mapping without Microcks (PRD §14): a flow reaches its contract by its
         # service.name, else by the label foundry-service-name of its API in Microcks, else by an
         # entry of this section, such as
         #   - service: order-service
         #     api: Order API
         #     version: "1.3"
         traffic: []
         """;

   private final ObjectMapper yaml = new ObjectMapper(new YAMLFactory()
         .disable(YAMLGenerator.Feature.WRITE_DOC_START_MARKER).enable(YAMLGenerator.Feature.MINIMIZE_QUOTES));
   private final Map<TeamSpaceId, Object> locks = new ConcurrentHashMap<>();
   private final Path directory;

   public FileSystemTeamSetups(Path directory) {
      this.directory = directory;
   }

   @Override
   public SetupState state(TeamSpaceId teamSpaceId) {
      return folder(teamSpaceId).state();
   }

   @Override
   public Optional<TeamSetup> setup(TeamSpaceId teamSpaceId) {
      return folder(teamSpaceId).configuration().map(node -> node.get(SETUP)).flatMap(FileSystemTeamSetups::chosen);
   }

   @Override
   public void record(TeamSpaceId teamSpaceId, TeamSetup setup) {
      synchronized (locks.computeIfAbsent(teamSpaceId, team -> new Object())) {
         TeamFolderFiles folder = folder(teamSpaceId);
         folder.state().requireSetupAllowed();
         ObjectNode configuration = folder.configuration().filter(JsonNode::isObject).map(ObjectNode.class::cast)
               .orElseGet(yaml::createObjectNode);
         if (!configuration.path("seed").isValueNode() || configuration.path("seed").asText().isBlank()) {
            configuration.put("seed", teamSpaceId.value());
         }
         chosen(configuration.path(SETUP))
               .ifPresent(previous -> forget(configuration, previous.contracts().repository()));
         allow(configuration, setup.contracts().repository());
         configuration.set(SETUP, written(setup));
         folder.replace(yamlText(configuration));
         if (setup.withoutMicrocks()) {
            folder.createMappings(MAPPINGS);
         }
      }
   }

   private TeamFolderFiles folder(TeamSpaceId teamSpaceId) {
      return new TeamFolderFiles(directory.resolve(teamSpaceId.value()), yaml);
   }

   private ObjectNode written(TeamSetup setup) {
      ObjectNode chosen = yaml.createObjectNode();
      ObjectNode contracts = chosen.putObject("contracts");
      contracts.put("forge", setup.contracts().repository().forge().identifier());
      contracts.put("repository", setup.contracts().repository().value());
      contracts.put("files", setup.contracts().files().value());
      chosen.put("delivery", setup.delivery().channel().identifier());
      setup.delivery().microcks().ifPresentOrElse(link -> chosen.set("microcks", microcks(link)),
            () -> chosen.put("microcks", SKIPPED));
      chosen.put("traffic", SKIPPED);
      chosen.put("ai", "none");
      return chosen;
   }

   private ObjectNode microcks(MicrocksLink link) {
      ObjectNode microcks = yaml.createObjectNode();
      microcks.put("url", link.address().toString());
      microcks.put("serviceAccount", link.account().name());
      return microcks;
   }

   private static void allow(ObjectNode configuration, RepositoryName repository) {
      JsonNode byForge = configuration.path(REPOSITORIES);
      ObjectNode repositories = byForge.isObject() ? (ObjectNode) byForge : configuration.putObject(REPOSITORIES);
      JsonNode names = repositories.path(repository.forge().identifier());
      ArrayNode allowed = names.isArray() ? (ArrayNode) names : repositories.putArray(repository.forge().identifier());
      boolean known = StreamSupport.stream(allowed.spliterator(), false)
            .anyMatch(name -> repository.value().equals(name.asText()));
      if (!known) {
         allowed.add(repository.value());
      }
   }

   /**
    * The repository a previous first launch allowed leaves the list: a re-run
    * replaces it.
    */
   private static void forget(ObjectNode configuration, RepositoryName repository) {
      JsonNode names = configuration.path(REPOSITORIES).path(repository.forge().identifier());
      Iterator<JsonNode> allowed = names.isArray() ? names.elements() : Collections.emptyIterator();
      while (allowed.hasNext()) {
         if (repository.value().equals(allowed.next().asText())) {
            allowed.remove();
         }
      }
   }

   /**
    * The choices of a previous first launch; none when absent or edited into
    * something unreadable.
    */
   private static Optional<TeamSetup> chosen(JsonNode setup) {
      try {
         return Optional.ofNullable(setup).filter(JsonNode::isObject).map(FileSystemTeamSetups::read);
      } catch (RuntimeException unreadable) {
         return Optional.empty();
      }
   }

   private static TeamSetup read(JsonNode setup) {
      JsonNode contracts = setup.path("contracts");
      JsonNode microcks = setup.path("microcks");
      Optional<MicrocksLink> link = Optional.of(microcks).filter(JsonNode::isObject)
            .map(node -> MicrocksLink.of(node.path("url").asText(), node.path("serviceAccount").asText()));
      return new TeamSetup(
            new ContractSource(
                  new RepositoryName(Forge.named(contracts.path("forge").asText()),
                        contracts.path("repository").asText()),
                  new ContractFilePattern(contracts.path("files").asText())),
            new DeliveryPlan(DeliveryChannel.named(setup.path("delivery").asText()), link));
   }

   private String yamlText(ObjectNode configuration) {
      try {
         return yaml.writeValueAsString(configuration);
      } catch (IOException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
   }

   /**
    * The {@code .foundry/} files of one team space, never reached through a link.
    */
   private record TeamFolderFiles(Path teamSpace, ObjectMapper yaml) {
      Path foundry() {
         return teamSpace.resolve(".foundry");
      }

      Path configurationFile() {
         return foundry().resolve("config.yaml");
      }

      SetupState state() {
         if (!Files.exists(configurationFile(), LinkOption.NOFOLLOW_LINKS)) {
            return SetupState.FIRST_LAUNCH;
         }
         if (!ownFile(configurationFile())) {
            return SetupState.CONFIGURED_IN_REPOSITORY;
         }
         return configuration().map(node -> node.has(SETUP) ? SetupState.SET_UP : SetupState.CONFIGURED_IN_REPOSITORY)
               .orElse(SetupState.CONFIGURED_IN_REPOSITORY);
      }

      /**
       * The configuration as an object; none when absent, a link, empty or
       * unreadable.
       */
      Optional<JsonNode> configuration() {
         Path file = configurationFile();
         if (!Files.exists(file, LinkOption.NOFOLLOW_LINKS) || !ownFile(file)) {
            return Optional.empty();
         }
         try {
            return Optional.ofNullable(yaml.readTree(Files.readString(file, StandardCharsets.UTF_8)))
                  .filter(JsonNode::isObject);
         } catch (IOException | RuntimeException unreadable) {
            return Optional.empty();
         }
      }

      void replace(String text) {
         Path folder = ownFolder();
         try {
            Path written = Files.createTempFile(folder, ".config", ".yaml");
            try {
               Files.writeString(written, text, StandardCharsets.UTF_8);
               Files.move(written, configurationFile(), StandardCopyOption.ATOMIC_MOVE,
                     StandardCopyOption.REPLACE_EXISTING);
            } finally {
               Files.deleteIfExists(written);
            }
         } catch (IOException unwritable) {
            throw new UncheckedIOException(unwritable);
         }
      }

      void createMappings(String text) {
         Path mappings = ownFolder().resolve("mappings.yaml");
         if (Files.exists(mappings, LinkOption.NOFOLLOW_LINKS)) {
            return;
         }
         try {
            Files.writeString(mappings, text, StandardCharsets.UTF_8, StandardOpenOption.CREATE_NEW,
                  StandardOpenOption.WRITE, LinkOption.NOFOLLOW_LINKS);
         } catch (IOException unwritable) {
            throw new UncheckedIOException(unwritable);
         }
      }

      /**
       * The {@code .foundry} folder, created when absent, refused when it leaves the
       * team space.
       */
      private Path ownFolder() {
         try {
            Files.createDirectories(foundry());
            if (Files.isSymbolicLink(foundry()) || !foundry().toRealPath().startsWith(teamSpace.toRealPath())) {
               throw new TeamSpaceConfiguredInRepository();
            }
            return foundry();
         } catch (IOException unwritable) {
            throw new UncheckedIOException(unwritable);
         }
      }

      private boolean ownFile(Path file) {
         try {
            return !Files.isSymbolicLink(file) && !Files.isSymbolicLink(foundry())
                  && file.toRealPath().startsWith(teamSpace.toRealPath());
         } catch (IOException unreachable) {
            return false;
         }
      }
   }
}
