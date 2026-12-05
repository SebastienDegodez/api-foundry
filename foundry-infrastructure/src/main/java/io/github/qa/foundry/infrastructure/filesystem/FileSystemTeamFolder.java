package io.github.qa.foundry.infrastructure.filesystem;

import io.github.qa.foundry.application.design.port.TeamDivergenceSettings;
import io.github.qa.foundry.domain.design.DivergenceHandling;
import io.github.qa.foundry.application.teamcontext.port.TeamContractSources;
import io.github.qa.foundry.application.teamcontext.port.TeamAiChoices;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.PrimarySource;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.MappingIterator;
import io.github.qa.foundry.application.teamcontext.port.ConfiguredSettings;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.shared.DisabledAlgorithms;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.MemoryFileNotReadable;
import io.github.qa.foundry.domain.teamcontext.PrLanguage;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.CharacterCodingException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.LinkOption;
import java.nio.file.Path;
import java.util.List;
import java.util.Optional;
import java.util.Arrays;
import java.util.stream.StreamSupport;
import com.fasterxml.jackson.databind.node.MissingNode;
import io.github.qa.foundry.application.teamcontext.port.TeamRepositories;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.domain.traffic.BodyAttributes;
import io.github.qa.foundry.domain.traffic.ReceptionSwitch;
import io.github.qa.foundry.domain.traffic.RetentionPeriod;
import io.github.qa.foundry.domain.traffic.TrafficSettings;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryLocationInvalid;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;
import java.util.logging.Logger;
import java.util.stream.Stream;

/**
 * Reads each team space's {@code .foundry/} folder under one directory:
 * {@code <directory>/<team space>/.foundry/} (PRD §10). Anti-Corruption Layer:
 * no YAML or file-system type leaves it. A missing folder or file reads as a
 * configuration without seed, in the default PR language and examples mode,
 * with no dictionary. Dictionaries are read from disk on every call: a file
 * changed in the repository is read again (story #55). A dictionary that is not
 * UTF-8 text, or whose real path leaves its team space's folder (a symbolic
 * link to another team's file, §11 Isolation), is refused with
 * {@link DictionaryNotReadable}. A {@code config.yaml} whose real path leaves
 * its team space's folder reads as absent: no seed, no repository allowed.
 */
public final class FileSystemTeamFolder
      implements
         TeamFolder,
         TeamRepositories,
         TeamFolderFiles,
         TeamTrafficSettings,
         TeamContractSources,
         TeamDivergenceSettings,
         TeamAiChoices {
   private static final String FOUNDRY_FOLDER = ".foundry";
   private static final String CONFIGURATION_FILE = "config.yaml";
   private static final String DICTIONARIES_FOLDER = "dictionaries";
   private static final String MEMORY_FOLDER = "memory";
   private static final Set<String> MEMORY_EXTENSIONS = Set.of("yaml", "yml");
   /**
    * The links (E3.4) and the transitions (E3.5) the team declares: not value
    * dictionaries.
    */
   private static final Set<String> RESERVED_FILES = Set.of("links.yaml", "transitions.yaml");
   private static final Set<String> DICTIONARY_EXTENSIONS = Set.of("csv", "yaml", "yml");

   private static final YAMLFactory YAML_FILES = new YAMLFactory();

   private static final Logger LOG = Logger.getLogger(FileSystemTeamFolder.class.getName());

   private final ObjectMapper yaml = new ObjectMapper(YAML_FILES);
   private final Set<String> unknownSources = ConcurrentHashMap.newKeySet();
   private final Path directory;

   public FileSystemTeamFolder(Path directory) {
      this.directory = directory;
   }

   @Override
   public TeamConfiguration configuration(TeamSpaceId teamSpaceId) {
      Path file = foundryFolder(teamSpaceId).resolve(CONFIGURATION_FILE);
      if (!ownConfiguration(teamSpaceId, file)) {
         return new TeamConfiguration(Optional.empty(), PrLanguage.configured(null));
      }
      JsonNode configuration = read(file);
      return new TeamConfiguration(text(configuration, "seed").map(Seed::new),
            PrLanguage.configured(text(configuration, "prLanguage").orElse(null)),
            ExamplesMode.configured(text(configuration, "examples").orElse(null)));
   }

   /**
    * The algorithms its {@code config.yaml} switches off (E1.12): the list under
    * {@code disabledAlgorithms}, in flow style ({@code [a, b]}) or block style,
    * read by the same YAML reader as the rest of the file; nothing for a file that
    * is absent, linked out of the team space, not YAML or not UTF-8 text, for a
    * value that is not a list, and for an item that is not text.
    */
   @Override
   public DisabledAlgorithms disabledAlgorithms(TeamSpaceId teamSpaceId) {
      Path file = foundryFolder(teamSpaceId).resolve(CONFIGURATION_FILE);
      if (!ownConfiguration(teamSpaceId, file)) {
         return DisabledAlgorithms.none();
      }
      try {
         JsonNode names = Optional.ofNullable(read(file)).map(configuration -> configuration.path("disabledAlgorithms"))
               .orElse(MissingNode.getInstance());
         return names.isArray() ? DisabledAlgorithms.of(texts(names)) : DisabledAlgorithms.none();
      } catch (UncheckedIOException unreadable) {
         return DisabledAlgorithms.none();
      }
   }

   /**
    * The AI provider its {@code config.yaml} names (E4.5):
    * {@code ai: copilot-cli}; none without the file or the key, for {@code none},
    * or for a value that is not a provider name: the team space then allows no AI.
    */
   @Override
   public Optional<AiProvider> aiProviderOf(TeamSpaceId teamSpaceId) {
      Path file = foundryFolder(teamSpaceId).resolve(CONFIGURATION_FILE);
      if (!ownConfiguration(teamSpaceId, file)) {
         return Optional.empty();
      }
      return text(read(file), "ai").flatMap(AiProvider::named);
   }

   /**
    * The repositories its {@code config.yaml} allows, by forge:
    * {@code repositories: {github: [payments/order-api]}}. A forge Foundry does
    * not know, or a name that is not one of its repositories, allows nothing.
    */
   @Override
   public AllowedRepositories repositories(TeamSpaceId teamSpaceId) {
      Path file = foundryFolder(teamSpaceId).resolve(CONFIGURATION_FILE);
      if (!ownConfiguration(teamSpaceId, file)) {
         return AllowedRepositories.none();
      }
      JsonNode byForge = Optional.ofNullable(read(file)).map(configuration -> configuration.path("repositories"))
            .orElse(MissingNode.getInstance());
      return new AllowedRepositories(
            Arrays.stream(Forge.values()).flatMap(forge -> names(byForge.path(forge.identifier()), forge)).toList());
   }

   /**
    * What its {@code config.yaml} sets for the traffic it receives (E2.2, §11
    * Données): {@code traffic: {bodyAliases: {request: [request_body], response:
    * [response_body]}, retentionDays: 7}}. A missing key reads as OpenTelemetry's
    * body attributes alone, kept 7 days; a retention that is not a whole number of
    * days from 1 to 30, the bound of the Settings screen, reads as 7 days. Its
    * Settings screen shows such a retention as invalid.
    */
   @Override
   public TrafficSettings settingsOf(TeamSpaceId teamSpaceId) {
      Path file = foundryFolder(teamSpaceId).resolve(CONFIGURATION_FILE);
      if (!ownConfiguration(teamSpaceId, file)) {
         return TrafficSettings.standard();
      }
      JsonNode traffic = Optional.ofNullable(read(file)).map(configuration -> configuration.path("traffic"))
            .orElse(MissingNode.getInstance());
      JsonNode aliases = traffic.path("bodyAliases");
      JsonNode days = traffic.path("retentionDays");
      return new TrafficSettings(
            BodyAttributes.withAliases(texts(aliases.path("request")), texts(aliases.path("response"))),
            days.canConvertToLong() && days.isIntegralNumber() && RetentionPeriod.allows(days.asLong())
                  ? RetentionPeriod.ofDays(days.asLong())
                  : RetentionPeriod.defaultPeriod());
   }

   /**
    * The settings of the Settings screen read from this {@code config.yaml} text
    * exactly as {@link #configuration} and {@link #settingsOf} read them (PRD §19,
    * §10): {@code prLanguage} as a scalar, {@code traffic.retentionDays} as
    * written and, when it is a whole number, as that number of days, before the
    * bound of 1 to 30 days is applied; whether the text is one YAML document. A
    * text that is not YAML gives {@link ConfiguredSettings#unread()}.
    */
   @Override
   public ConfiguredSettings readConfiguration(String text) {
      try (MappingIterator<JsonNode> documents = yaml.readerFor(JsonNode.class).readValues(text)) {
         List<JsonNode> read = documents.readAll();
         JsonNode configuration = read.isEmpty() ? MissingNode.getInstance() : read.getFirst();
         JsonNode days = configuration.path("traffic").path("retentionDays");
         return new ConfiguredSettings(read.size() <= 1, text(configuration, "prLanguage"),
               Optional.of(days).filter(node -> node.isValueNode() && !node.isNull()).map(JsonNode::asText),
               Optional.of(days)
                     .filter(node -> node.isIntegralNumber() && node.canConvertToLong() && node.asLong() >= 1)
                     .map(JsonNode::asLong));
      } catch (IOException | RuntimeException notYaml) {
         return ConfiguredSettings.unread();
      }
   }

   /**
    * How the team follows its divergences up (E2.6, E2.10, E2.13): the block
    * {@code divergences} of its own {@code config.yaml}; the defaults without one.
    */
   @Override
   public DivergenceHandling handlingOf(TeamSpaceId teamSpaceId) {
      Path file = foundryFolder(teamSpaceId).resolve(CONFIGURATION_FILE);
      if (!ownConfiguration(teamSpaceId, file)) {
         return DivergenceHandling.standard();
      }
      return Optional.ofNullable(read(file)).map(DivergenceSettingsBlock::read).orElseGet(DivergenceHandling::standard);
   }

   /**
    * Whether the team space receives traffic (E2.5): {@code traffic: {enabled:
    * false}} in its {@code config.yaml} switches its reception off; anything else,
    * or nothing, leaves it on.
    */
   @Override
   public ReceptionSwitch receptionOf(TeamSpaceId teamSpaceId) {
      Path file = foundryFolder(teamSpaceId).resolve(CONFIGURATION_FILE);
      if (!ownConfiguration(teamSpaceId, file)) {
         return ReceptionSwitch.ON;
      }
      JsonNode enabled = Optional.ofNullable(read(file)).map(configuration -> configuration.path("traffic"))
            .orElse(MissingNode.getInstance()).path("enabled");
      return enabled.isBoolean() && !enabled.booleanValue() ? ReceptionSwitch.OFF : ReceptionSwitch.ON;
   }

   /**
    * The primary source it designates for the contracts both Microcks and its
    * repository hold (E2.4): {@code sources: {primary: microcks}} in its
    * {@code config.yaml} designates Microcks; anything else, or nothing, the
    * repository.
    */
   @Override
   public PrimarySource primarySource(TeamSpaceId teamSpaceId) {
      Path file = foundryFolder(teamSpaceId).resolve(CONFIGURATION_FILE);
      if (!ownConfiguration(teamSpaceId, file)) {
         return PrimarySource.GIT;
      }
      JsonNode primary = Optional.ofNullable(read(file)).map(configuration -> configuration.path("sources"))
            .orElse(MissingNode.getInstance()).path("primary");
      return primary.isTextual() ? designated(teamSpaceId, primary.asText()) : PrimarySource.GIT;
   }

   /**
    * The source that value names; the repository, with one warning per team space
    * and value, for any other: the value is logged only as letters, digits,
    * {@code .}, {@code _} and {@code -}, at most 40 of them.
    */
   private PrimarySource designated(TeamSpaceId teamSpaceId, String value) {
      return PrimarySource.named(value).orElseGet(() -> {
         if (unknownSources.add(teamSpaceId.value() + "\n" + value)) {
            LOG.warning(() -> "The primary source of " + teamSpaceId.value() + " is unknown (" + sanitized(value)
                  + "): the repository stays primary");
         }
         return PrimarySource.GIT;
      });
   }

   private static String sanitized(String value) {
      StringBuilder kept = new StringBuilder();
      value.chars()
            .filter(character -> character < 128
                  && (Character.isLetterOrDigit(character) || character == '.' || character == '_' || character == '-'))
            .limit(40).forEach(kept::appendCodePoint);
      return kept.toString();
   }

   private static List<String> texts(JsonNode names) {
      return StreamSupport.stream(names.spliterator(), false).filter(JsonNode::isTextual).map(JsonNode::asText)
            .toList();
   }

   private static Stream<RepositoryName> names(JsonNode names, Forge forge) {
      return StreamSupport.stream(names.spliterator(), false).filter(JsonNode::isTextual)
            .flatMap(name -> repository(forge, name.asText()));
   }

   private static Stream<RepositoryName> repository(Forge forge, String name) {
      try {
         return Stream.of(new RepositoryName(forge, name));
      } catch (RepositoryLocationInvalid notARepository) {
         return Stream.empty();
      }
   }

   @Override
   public List<DictionaryName> dictionaries(TeamSpaceId teamSpaceId) {
      Path folder = foundryFolder(teamSpaceId).resolve(DICTIONARIES_FOLDER);
      if (!Files.isDirectory(folder)) {
         return List.of();
      }
      try (Stream<Path> files = Files.list(folder)) {
         return files.filter(Files::isRegularFile).map(file -> file.getFileName().toString())
               .filter(FileSystemTeamFolder::isDictionary).sorted().map(DictionaryName::new).toList();
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   @Override
   public List<TeamDictionary> readDictionaries(TeamSpaceId teamSpaceId) {
      Path teamSpace = directory.resolve(teamSpaceId.value());
      Path folder = foundryFolder(teamSpaceId).resolve(DICTIONARIES_FOLDER);
      return dictionaries(teamSpaceId).stream()
            .map(name -> dictionary(name, readText(teamSpace, name, folder.resolve(name.value())))).toList();
   }

   /**
    * The {@code .yaml} and {@code .yml} files of {@code .foundry/memory/}, in name
    * order, read as YAML dictionaries (E4.2); one that cannot be, is not UTF-8
    * text or whose real path leaves the team space's folder is refused with
    * {@link MemoryFileNotReadable}.
    */
   @Override
   public List<TeamDictionary> readMemory(TeamSpaceId teamSpaceId) {
      Path teamSpace = directory.resolve(teamSpaceId.value());
      Path folder = foundryFolder(teamSpaceId).resolve(MEMORY_FOLDER);
      return memoryFiles(teamSpaceId).stream()
            .map(name -> memory(name, readMemoryText(teamSpace, name, folder.resolve(name.value())))).toList();
   }

   /**
    * The UTF-8 text of one of the team space's memory files; empty for any other
    * name (§11 Isolation).
    */
   @Override
   public Optional<String> memoryText(TeamSpaceId teamSpaceId, DictionaryName file) {
      if (!memoryFiles(teamSpaceId).contains(file)) {
         return Optional.empty();
      }
      return Optional.of(readMemoryText(directory.resolve(teamSpaceId.value()), file,
            foundryFolder(teamSpaceId).resolve(MEMORY_FOLDER).resolve(file.value())));
   }

   private List<DictionaryName> memoryFiles(TeamSpaceId teamSpaceId) {
      Path folder = foundryFolder(teamSpaceId).resolve(MEMORY_FOLDER);
      if (!Files.isDirectory(folder)) {
         return List.of();
      }
      try (Stream<Path> files = Files.list(folder)) {
         return files.filter(Files::isRegularFile).map(file -> file.getFileName().toString())
               .filter(name -> MEMORY_EXTENSIONS.contains(name.substring(name.lastIndexOf('.') + 1))).sorted()
               .map(DictionaryName::new).toList();
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private static TeamDictionary memory(DictionaryName name, String content) {
      try {
         return DictionaryFiles.yaml(name, YAML_FILES, content);
      } catch (DictionaryNotReadable unreadable) {
         throw new MemoryFileNotReadable(name);
      }
   }

   private static String readMemoryText(Path teamSpace, DictionaryName name, Path file) {
      try {
         return readText(teamSpace, name, file);
      } catch (DictionaryNotReadable unreadable) {
         throw new MemoryFileNotReadable(name);
      }
   }

   private static TeamDictionary dictionary(DictionaryName name, String content) {
      return name.value().endsWith(".csv")
            ? DictionaryFiles.csv(name, content)
            : DictionaryFiles.yaml(name, YAML_FILES, content);
   }

   /** The UTF-8 text of a dictionary whose real path stays in its team space. */
   private static String readText(Path teamSpace, DictionaryName name, Path file) {
      try {
         if (!file.toRealPath().startsWith(teamSpace.toRealPath())) {
            throw new DictionaryNotReadable(name);
         }
         return Files.readString(file, StandardCharsets.UTF_8);
      } catch (CharacterCodingException notUtf8) {
         throw new DictionaryNotReadable(name);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private Path foundryFolder(TeamSpaceId teamSpaceId) {
      return directory.resolve(teamSpaceId.value()).resolve(FOUNDRY_FOLDER);
   }

   private JsonNode read(Path file) {
      try {
         return yaml.readTree(file.toFile());
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private static Optional<String> text(JsonNode configuration, String key) {
      return Optional.ofNullable(configuration).map(node -> node.get(key)).filter(JsonNode::isValueNode)
            .map(JsonNode::asText).filter(value -> !value.isBlank());
   }

   /**
    * The UTF-8 text of one of the team space's dictionaries; empty for any other
    * name, a path or a dictionary of another team space included (§11 Isolation).
    */
   @Override
   public Optional<String> dictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) {
      if (!dictionaries(teamSpaceId).contains(dictionary)) {
         return Optional.empty();
      }
      return Optional.of(readText(directory.resolve(teamSpaceId.value()), dictionary,
            foundryFolder(teamSpaceId).resolve(DICTIONARIES_FOLDER).resolve(dictionary.value())));
   }

   /**
    * The UTF-8 text of {@code config.yaml}; none when there is none, when it is
    * not UTF-8 text, or when its real path leaves the team space's folder: another
    * team's configuration is never read nor proposed (§11 Isolation).
    */
   @Override
   public Optional<String> configurationText(TeamSpaceId teamSpaceId) {
      Path file = foundryFolder(teamSpaceId).resolve(CONFIGURATION_FILE);
      if (!ownConfiguration(teamSpaceId, file)) {
         return Optional.empty();
      }
      try {
         return Optional.of(Files.readString(file, StandardCharsets.UTF_8));
      } catch (CharacterCodingException notUtf8) {
         return Optional.empty();
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   /**
    * Whether a {@code config.yaml} exists that {@link #configurationText} does not
    * read: linked out of the team space's folder, not a regular file, or not UTF-8
    * text (E4.3, E5.3).
    */
   @Override
   public boolean configurationUnreadable(TeamSpaceId teamSpaceId) {
      Path file = foundryFolder(teamSpaceId).resolve(CONFIGURATION_FILE);
      return Files.exists(file, LinkOption.NOFOLLOW_LINKS) && configurationText(teamSpaceId).isEmpty();
   }

   /**
    * Whether this {@code config.yaml} is a file whose real path stays in the team
    * space's folder: one linked elsewhere reads as absent, so that it allows no
    * repository (§11 Isolation).
    */
   private boolean ownConfiguration(TeamSpaceId teamSpaceId, Path file) {
      if (!Files.isRegularFile(file)) {
         return false;
      }
      try {
         return file.toRealPath().startsWith(directory.resolve(teamSpaceId.value()).toRealPath());
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   /** This text read with the rules of {@link #readDictionaries}. */
   @Override
   public TeamDictionary readDictionary(DictionaryName dictionary, String text) {
      return dictionary(dictionary, text);
   }

   /**
    * A value dictionary: a {@code .csv}, {@code .yaml} or {@code .yml} file, but
    * not {@code links.yaml} nor {@code transitions.yaml}, reserved names that hold
    * the team's links (E3.4) and transitions (E3.5).
    */
   private static boolean isDictionary(String fileName) {
      int dot = fileName.lastIndexOf('.');
      return dot > 0 && DICTIONARY_EXTENSIONS.contains(fileName.substring(dot + 1))
            && !RESERVED_FILES.contains(fileName);
   }
}
