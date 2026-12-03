package io.github.qa.foundry.infrastructure.teamspace;

import io.github.qa.foundry.application.traffic.port.TrafficTokens;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.TrafficToken;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.security.MessageDigest;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * The team tokens an administrator issued (E2.7), from the file named by the
 * instance setting {@code foundry.traffic.tokens-path}, mounted from an
 * existing Kubernetes Secret: one {@code <team space>=<token>} line per team
 * space, blank lines and lines starting with {@code #} ignored. A malformed
 * line, an invalid token or a token issued twice stops the start, never naming
 * the token. Without the file, no token is issued: every export is refused. A
 * token is compared in constant time.
 */
public final class ConfiguredTrafficTokens implements TrafficTokens {
   private final Map<TeamSpaceId, TrafficToken> tokens;

   public ConfiguredTrafficTokens(Map<TeamSpaceId, TrafficToken> tokens) {
      if (tokens.values().stream().distinct().count() != tokens.size()) {
         throw new IllegalArgumentException("foundry.traffic.tokens-path: a token designates one team space only");
      }
      this.tokens = Map.copyOf(tokens);
   }

   /** The tokens of that file; none when there is no file. */
   public static ConfiguredTrafficTokens read(Optional<Path> file) {
      return new ConfiguredTrafficTokens(file.map(ConfiguredTrafficTokens::lines).orElse(List.of()).stream()
            .map(String::strip).filter(line -> !line.isEmpty() && !line.startsWith("#"))
            .collect(LinkedHashMap::new, (issued, line) -> issue(issued, line), Map::putAll));
   }

   @Override
   public Optional<TeamSpaceId> teamSpaceOf(TrafficToken token) {
      byte[] presented = token.value().getBytes(StandardCharsets.UTF_8);
      return tokens.entrySet().stream().filter(
            issued -> MessageDigest.isEqual(issued.getValue().value().getBytes(StandardCharsets.UTF_8), presented))
            .map(Map.Entry::getKey).findFirst();
   }

   @Override
   public Optional<TrafficToken> tokenOf(TeamSpaceId teamSpaceId) {
      return Optional.ofNullable(tokens.get(teamSpaceId));
   }

   private static void issue(Map<TeamSpaceId, TrafficToken> issued, String line) {
      int equals = line.indexOf('=');
      if (equals <= 0) {
         throw new IllegalArgumentException("foundry.traffic.tokens-path: each line is <team space>=<token>");
      }
      TeamSpaceId teamSpace = new TeamSpaceId(line.substring(0, equals).strip());
      if (issued.put(teamSpace, new TrafficToken(line.substring(equals + 1).strip())) != null) {
         throw new IllegalArgumentException("foundry.traffic.tokens-path: " + teamSpace.value() + " has two tokens");
      }
   }

   private static List<String> lines(Path file) {
      try {
         return Files.readAllLines(file, StandardCharsets.UTF_8);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
