package io.github.qa.foundry.infrastructure.filesystem;

import com.fasterxml.jackson.core.JacksonException;
import com.fasterxml.jackson.core.JsonParser;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import io.github.qa.foundry.application.teamcontext.api.AuditRuleChoices;
import io.github.qa.foundry.application.teamcontext.api.AuditRulesNotReadable;
import io.github.qa.foundry.application.teamcontext.port.TeamAuditRules;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.LinkOption;
import java.nio.file.Path;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.StreamSupport;

/**
 * Reads each team space's
 * {@code <directory>/<team space>/.foundry/rules/audit.yaml} (E1.18, PRD §10),
 * read again at each call:
 *
 * <pre>
 * version: 3            # the version of the team's ruleset, from 1 (1 when absent)
 * sets: [security]      # the sets of rules turned on, optional
 * levels:               # the setting of some rules, optional
 *   audit.error-responses: warning
 *   audit.naming: disabled
 * </pre>
 *
 * Anti-Corruption Layer: no YAML or file-system type leaves it. No file reads
 * as none. A file whose real path leaves its team space's folder (a symbolic
 * link, §11 Isolation), a symbolic link to nothing, a file that cannot be read,
 * an empty file, or a file of another shape (not a mapping, a key written
 * twice, a version that is not a whole number from 1 within an {@code int},
 * sets that are not a list of names, levels that are not a mapping of names) is
 * refused with {@link AuditRulesNotReadable}. What the names mean is Contract
 * governance's business.
 */
public final class FileSystemTeamAuditRules implements TeamAuditRules {
   private static final String RULES_FILE = ".foundry/rules/audit.yaml";

   private final ObjectMapper yaml = new ObjectMapper(new YAMLFactory())
         .enable(JsonParser.Feature.STRICT_DUPLICATE_DETECTION);
   private final Path directory;

   public FileSystemTeamAuditRules(Path directory) {
      this.directory = directory;
   }

   @Override
   public Optional<AuditRuleChoices> read(TeamSpaceId teamSpaceId) {
      Path teamSpace = directory.resolve(teamSpaceId.value());
      Path file = teamSpace.resolve(RULES_FILE);
      if (!Files.exists(file, LinkOption.NOFOLLOW_LINKS)) {
         return Optional.empty();
      }
      JsonNode rules = read(teamSpace, file);
      if (!rules.isObject()) {
         throw new AuditRulesNotReadable();
      }
      return Optional.of(new AuditRuleChoices(version(rules.path("version")), sets(rules.path("sets")),
            levels(rules.path("levels"))));
   }

   private static int version(JsonNode version) {
      if (version.isMissingNode()) {
         return 1;
      }
      if (!version.isIntegralNumber() || !version.canConvertToInt() || version.asInt() < 1) {
         throw new AuditRulesNotReadable();
      }
      return version.asInt();
   }

   private static List<String> sets(JsonNode sets) {
      if (sets.isMissingNode() || sets.isNull()) {
         return List.of();
      }
      if (!sets.isArray()) {
         throw new AuditRulesNotReadable();
      }
      return StreamSupport.stream(sets.spliterator(), false).map(FileSystemTeamAuditRules::text).toList();
   }

   private static Map<String, String> levels(JsonNode levels) {
      if (levels.isMissingNode() || levels.isNull()) {
         return Map.of();
      }
      if (!levels.isObject()) {
         throw new AuditRulesNotReadable();
      }
      Map<String, String> read = new LinkedHashMap<>();
      levels.properties().forEach(level -> read.put(level.getKey(), text(level.getValue())));
      return read;
   }

   private static String text(JsonNode node) {
      if (!node.isTextual()) {
         throw new AuditRulesNotReadable();
      }
      return node.asText();
   }

   private JsonNode read(Path teamSpace, Path file) {
      try {
         if (!Files.isRegularFile(file) || !file.toRealPath().startsWith(teamSpace.toRealPath())) {
            throw new AuditRulesNotReadable();
         }
         return Optional.ofNullable(yaml.readTree(file.toFile())).orElseThrow(AuditRulesNotReadable::new);
      } catch (JacksonException notYaml) {
         throw new AuditRulesNotReadable();
      } catch (IOException unreadable) {
         throw new AuditRulesNotReadable();
      }
   }
}
