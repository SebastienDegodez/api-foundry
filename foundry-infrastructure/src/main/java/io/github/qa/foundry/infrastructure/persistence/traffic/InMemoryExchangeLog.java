package io.github.qa.foundry.infrastructure.persistence.traffic;

import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.Exchange;
import io.github.qa.foundry.domain.traffic.HttpMessage;
import io.github.qa.foundry.domain.traffic.MessageBody;
import io.github.qa.foundry.domain.traffic.ReceivedTraffic;
import io.github.qa.foundry.domain.traffic.TrafficHistory;
import java.time.Instant;
import java.util.ArrayDeque;
import java.util.Deque;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;

/**
 * The exchange log kept in the replica's memory, one log per team space (§11
 * Isolation), never written to disk nor to a repository (§11 Données). Each
 * team space keeps at most {@code receptions} receptions and at most
 * {@code characters} characters of exchanges (method, path, query, header names
 * and values, bodies), the oldest forgotten first, so that a Collector cannot
 * exhaust the replica's memory (§11 Innocuité). The last reception is kept even
 * alone over the bound: the receiver already bounds one export.
 */
public final class InMemoryExchangeLog implements ExchangeLog {
   private final Map<TeamSpaceId, TeamLog> logs = new ConcurrentHashMap<>();
   private final Bounds bounds;

   public InMemoryExchangeLog(int receptions, long characters) {
      this.bounds = new Bounds(receptions, characters);
   }

   @Override
   public void append(TeamSpaceId teamSpaceId, ReceivedTraffic traffic) {
      logs.compute(teamSpaceId, (team, log) -> (log == null ? new TeamLog() : log).appended(traffic, bounds));
   }

   @Override
   public TrafficHistory history(TeamSpaceId teamSpaceId) {
      TeamLog log = logs.get(teamSpaceId);
      return log == null ? TrafficHistory.empty() : new TrafficHistory(log.receptions());
   }

   @Override
   public void forgetBefore(TeamSpaceId teamSpaceId, Instant oldestKept) {
      logs.computeIfPresent(teamSpaceId, (team, log) -> log.forgotten(oldestKept));
   }

   @Override
   public Set<TeamSpaceId> teamSpaces() {
      return Set.copyOf(logs.keySet());
   }

   /** The characters one reception holds, what its bound counts. */
   static long characters(ReceivedTraffic traffic) {
      return traffic.reception().exchanges().stream().mapToLong(InMemoryExchangeLog::characters).sum();
   }

   private static long characters(Exchange exchange) {
      return exchange.request().line().method().value().length() + exchange.request().line().target().path().length()
            + exchange.request().line().target().query().map(String::length).orElse(0)
            + characters(exchange.request().message()) + characters(exchange.response().message());
   }

   private static long characters(HttpMessage message) {
      return message.headers().values().entrySet().stream()
            .mapToLong(header -> header.getKey().length() + header.getValue().length()).sum()
            + message.body().map(MessageBody::content).map(String::length).orElse(0);
   }

   private record Bounds(int receptions, long characters) {
   }

   private record Kept(ReceivedTraffic traffic, long characters) {
   }

   private static final class TeamLog {
      private final Deque<Kept> kept = new ArrayDeque<>();
      private long characters;

      synchronized TeamLog appended(ReceivedTraffic traffic, Bounds bounds) {
         Kept entry = new Kept(traffic, characters(traffic));
         kept.addLast(entry);
         characters += entry.characters();
         while (kept.size() > 1 && (kept.size() > bounds.receptions() || characters > bounds.characters())) {
            characters -= kept.removeFirst().characters();
         }
         return this;
      }

      synchronized TeamLog forgotten(Instant oldestKept) {
         kept.removeIf(entry -> entry.traffic().receivedAt().isBefore(oldestKept));
         characters = kept.stream().mapToLong(Kept::characters).sum();
         return kept.isEmpty() ? null : this;
      }

      synchronized List<ReceivedTraffic> receptions() {
         return kept.stream().map(Kept::traffic).toList();
      }
   }
}
