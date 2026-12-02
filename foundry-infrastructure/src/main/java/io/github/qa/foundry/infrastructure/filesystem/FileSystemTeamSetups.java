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
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Optional;
import java.util.stream.StreamSupport;

/**
 * The first launch of each team space in its own {@code .foundry/} folder under
 * one directory (E5.6, PRD §10): the key {@code setup} of {@code config.yaml}
 * holds its choices ({@code contracts}, {@code delivery}, {@code microcks},
 * {@code traffic: skipped}, {@code ai: none}); recording them also allows the
 * repository of the contracts under {@code repositories} and writes a seed, the
 * team space's name, when there is none, so that the space generates at once
 * (E1.7). Every other key is kept. Microcks skipped, a {@code mappings.yaml}
 * with an empty {@code traffic} section is written when the folder has none:
 * without Microcks, flows reach their contract by {@code service.name} or by
 * that file (§14). Anti-Corruption Layer: no YAML or file-system type leaves
 * it.
 */
public final class FileSystemTeamSetups implements TeamSetups {
   private static final String SETUP = "setup";
   private static final String SKIPPED = "skipped";
   private static final String MAPPINGS = """
         # Flow -> contract mapping without Microcks (PRD §14): a flow reaches its contract by its
         # service.name, else by an entry of this section, such as
         #   - service: order-service
         #     contract: payments/order-api/openapi.yaml
         traffic: []
         """;

   private final ObjectMapper yaml = new ObjectMapper(new YAMLFactory()
         .disable(YAMLGenerator.Feature.WRITE_DOC_START_MARKER).enable(YAMLGenerator.Feature.MINIMIZE_QUOTES));
   private final Path directory;

   public FileSystemTeamSetups(Path directory) {
      this.directory = directory;
   }

   @Override
   public SetupState state(TeamSpaceId teamSpaceId) {
      Path file = configuration(teamSpaceId);
      if (!Files.isRegularFile(file)) {
         return SetupState.FIRST_LAUNCH;
      }
      return read(file).has(SETUP) ? SetupState.SET_UP : SetupState.CONFIGURED_IN_REPOSITORY;
   }

   @Override
   public Optional<TeamSetup> setup(TeamSpaceId teamSpaceId) {
      Path file = configuration(teamSpaceId);
      return Optional.of(file).filter(Files::isRegularFile).map(this::read).map(node -> node.get(SETUP))
            .filter(JsonNode::isObject).map(FileSystemTeamSetups::chosen);
   }

   @Override
   public void record(TeamSpaceId teamSpaceId, TeamSetup setup) {
      Path file = configuration(teamSpaceId);
      ObjectNode configuration = Optional.of(file).filter(Files::isRegularFile).map(this::read)
            .filter(JsonNode::isObject).map(ObjectNode.class::cast).orElseGet(yaml::createObjectNode);
      if (!configuration.path("seed").isValueNode() || configuration.path("seed").asText().isBlank()) {
         configuration.put("seed", teamSpaceId.value());
      }
      allow(configuration, setup.contracts().repository());
      configuration.set(SETUP, written(setup));
      write(file, yamlText(configuration));
      Path mappings = file.resolveSibling("mappings.yaml");
      if (setup.withoutMicrocks() && !Files.exists(mappings)) {
         write(mappings, MAPPINGS);
      }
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
      JsonNode byForge = configuration.path("repositories");
      ObjectNode repositories = byForge.isObject() ? (ObjectNode) byForge : configuration.putObject("repositories");
      JsonNode names = repositories.path(repository.forge().identifier());
      ArrayNode allowed = names.isArray() ? (ArrayNode) names : repositories.putArray(repository.forge().identifier());
      boolean known = StreamSupport.stream(allowed.spliterator(), false)
            .anyMatch(name -> repository.value().equals(name.asText()));
      if (!known) {
         allowed.add(repository.value());
      }
   }

   private static TeamSetup chosen(JsonNode setup) {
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

   private Path configuration(TeamSpaceId teamSpaceId) {
      return directory.resolve(teamSpaceId.value()).resolve(".foundry").resolve("config.yaml");
   }

   private JsonNode read(Path file) {
      try {
         return Optional.ofNullable(yaml.readTree(file.toFile())).orElseGet(yaml::createObjectNode);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private String yamlText(ObjectNode configuration) {
      try {
         return yaml.writeValueAsString(configuration);
      } catch (IOException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
   }

   private static void write(Path file, String text) {
      try {
         Files.createDirectories(file.getParent());
         Files.writeString(file, text, StandardCharsets.UTF_8);
      } catch (IOException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
   }
}
