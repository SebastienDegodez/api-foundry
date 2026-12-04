package io.github.qa.foundry.infrastructure.persistence.traffic;

import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.Exchange;
import io.github.qa.foundry.domain.traffic.HostName;
import io.github.qa.foundry.domain.traffic.ServiceName;
import io.github.qa.foundry.domain.traffic.TraceId;
import io.github.qa.foundry.domain.traffic.HttpMessage;
import io.github.qa.foundry.domain.traffic.MessageBody;
import io.github.qa.foundry.domain.traffic.ReceivedTraffic;
import io.github.qa.foundry.domain.traffic.TrafficHistory;
import java.time.Instant;
import java.util.ArrayDeque;
import java.util.Comparator;
import java.util.Deque;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;

/**
 * The exchange log kept in the replica's memory, one log per team space (§11
 * Isolation), never written to disk nor to a repository (§11 Données). What a
 * reception costs is counted in characters: those of its exchanges (method,
 * path, query, header names and values, bodies, service, host and trace id)
 * plus {@link #EXCHANGE_OVERHEAD} for each exchange, the objects that hold it,
 * so that many tiny exchanges cost what they weigh. Each team space keeps at
 * most {@code receptions} receptions and {@code characters} characters, and all
 * team spaces together at most {@code allCharacters}, the oldest reception
 * forgotten first, of the team space then of the replica, so that no Collector,
 * nor all of them, can exhaust the replica's memory (§11 Innocuité). The last
 * reception is kept even alone over the bound: the receiver already bounds one
 * export.
 */
public final class InMemoryExchangeLog implements ExchangeLog {
   /** The characters an exchange costs beyond its text: the objects holding it. */
   static final long EXCHANGE_OVERHEAD = 512;

   private final Teams teams = new Teams();
   private final Bounds bounds;

   public InMemoryExchangeLog(int receptions, long characters, long allCharacters) {
      this.bounds = new Bounds(receptions, characters, allCharacters);
   }

   @Override
   public void append(TeamSpaceId teamSpaceId, ReceivedTraffic traffic) {
      teams.append(teamSpaceId, new Kept(traffic, characters(traffic)), bounds);
   }

   @Override
   public TrafficHistory history(TeamSpaceId teamSpaceId) {
      List<ReceivedTraffic> receptions = teams.receptions(teamSpaceId);
      return receptions.isEmpty() ? TrafficHistory.empty() : new TrafficHistory(receptions);
   }

   @Override
   public Optional<Instant> completeSince(TeamSpaceId teamSpaceId) {
      return teams.completeSince(teamSpaceId);
   }

   @Override
   public void forgetBefore(TeamSpaceId teamSpaceId, Instant oldestKept) {
      teams.forgetBefore(teamSpaceId, oldestKept);
   }

   @Override
   public Set<TeamSpaceId> teamSpaces() {
      return teams.teamSpaces();
   }

   /** The characters one reception costs, what its bounds count. */
   static long characters(ReceivedTraffic traffic) {
      return traffic.reception().exchanges().stream().mapToLong(InMemoryExchangeLog::characters).sum();
   }

   private static long characters(Exchange exchange) {
      return EXCHANGE_OVERHEAD + exchange.request().line().method().value().length()
            + exchange.request().line().target().path().length()
            + exchange.request().line().target().query().map(String::length).orElse(0)
            + characters(exchange.request().message()) + characters(exchange.response().message())
            + exchange.flow().service().map(ServiceName::value).map(String::length).orElse(0)
            + exchange.flow().host().map(HostName::value).map(String::length).orElse(0)
            + exchange.trace().map(TraceId::value).map(String::length).orElse(0);
   }

   private static long characters(HttpMessage message) {
      return message.headers().values().entrySet().stream()
            .mapToLong(header -> header.getKey().length() + header.getValue().length()).sum()
            + message.body().map(MessageBody::content).map(String::length).orElse(0);
   }

   private record Bounds(int receptions, long characters, long allCharacters) {
   }

   private record Kept(ReceivedTraffic traffic, long characters) {
   }

   /** The logs of every team space and the characters they cost together. */
   private static final class Teams {
      private final Map<TeamSpaceId, TeamLog> logs = new HashMap<>();
      private long characters;

      synchronized void append(TeamSpaceId teamSpaceId, Kept entry, Bounds bounds) {
         TeamLog log = logs.computeIfAbsent(teamSpaceId, team -> new TeamLog());
         characters += entry.characters() - log.appended(entry, bounds);
         while (characters > bounds.allCharacters()) {
            Optional<TeamSpaceId> oldest = oldestBut(entry);
            if (oldest.isEmpty()) {
               return;
            }
            characters -= logs.get(oldest.get()).forgetOldest();
            logs.values().removeIf(TeamLog::isEmpty);
         }
      }

      synchronized List<ReceivedTraffic> receptions(TeamSpaceId teamSpaceId) {
         TeamLog log = logs.get(teamSpaceId);
         return log == null ? List.of() : log.receptions();
      }

      synchronized Optional<Instant> completeSince(TeamSpaceId teamSpaceId) {
         return Optional.ofNullable(logs.get(teamSpaceId)).flatMap(TeamLog::completeSince);
      }

      synchronized void forgetBefore(TeamSpaceId teamSpaceId, Instant oldestKept) {
         TeamLog log = logs.get(teamSpaceId);
         if (log == null) {
            return;
         }
         characters -= log.forgotten(oldestKept);
         logs.values().removeIf(TeamLog::isEmpty);
      }

      synchronized Set<TeamSpaceId> teamSpaces() {
         return Set.copyOf(logs.keySet());
      }

      /**
       * The team space whose oldest reception is the oldest of all, but the one just
       * kept.
       */
      private Optional<TeamSpaceId> oldestBut(Kept justKept) {
         return logs.entrySet().stream().filter(team -> team.getValue().oldest() != justKept)
               .min(Comparator.comparing(team -> team.getValue().oldest().traffic().receivedAt()))
               .map(Map.Entry::getKey);
      }
   }

   private static final class TeamLog {
      private final Deque<Kept> kept = new ArrayDeque<>();
      private long characters;
      private Instant first;
      private boolean cut;

      /**
       * Keeps the entry within the team space's bounds; answers the characters
       * forgotten.
       */
      long appended(Kept entry, Bounds bounds) {
         if (first == null) {
            first = entry.traffic().receivedAt();
         }
         kept.addLast(entry);
         characters += entry.characters();
         long forgotten = 0;
         while (kept.size() > 1 && (kept.size() > bounds.receptions() || characters > bounds.characters())) {
            forgotten += forgetOldest();
         }
         return forgotten;
      }

      long forgetOldest() {
         cut = true;
         long forgotten = kept.removeFirst().characters();
         characters -= forgotten;
         return forgotten;
      }

      /**
       * Forgets the receptions before {@code oldestKept}; answers the characters
       * forgotten.
       */
      long forgotten(Instant oldestKept) {
         long before = characters;
         kept.removeIf(entry -> entry.traffic().receivedAt().isBefore(oldestKept));
         characters = kept.stream().mapToLong(Kept::characters).sum();
         return before - characters;
      }

      /**
       * Its first reception, or the oldest it keeps once a bound made it forget one:
       * what it keeps is complete since then.
       */
      Optional<Instant> completeSince() {
         if (cut) {
            return Optional.ofNullable(kept.peekFirst()).map(entry -> entry.traffic().receivedAt());
         }
         return Optional.ofNullable(first);
      }

      Kept oldest() {
         return kept.peekFirst();
      }

      boolean isEmpty() {
         return kept.isEmpty();
      }

      List<ReceivedTraffic> receptions() {
         return kept.stream().map(Kept::traffic).toList();
      }
   }
}
