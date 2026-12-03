package io.github.qa.foundry.infrastructure.persistence.traffic;

import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.ReceivedTraffic;
import io.github.qa.foundry.domain.traffic.TrafficHistory;
import java.time.Instant;
import java.util.ArrayDeque;
import java.util.Deque;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;

/**
 * The exchange log kept in the replica's memory, one log per team space (§11
 * Isolation), never written to disk nor to a repository (§11 Données). Each
 * team space keeps at most {@code limit} receptions, the oldest forgotten
 * first, so that a Collector cannot exhaust the replica's memory (§11
 * Innocuité).
 */
public final class InMemoryExchangeLog implements ExchangeLog {
   private final Map<TeamSpaceId, Deque<ReceivedTraffic>> logs = new ConcurrentHashMap<>();
   private final int limit;

   public InMemoryExchangeLog(int limit) {
      this.limit = limit;
   }

   @Override
   public void append(TeamSpaceId teamSpaceId, ReceivedTraffic traffic) {
      logs.compute(teamSpaceId, (team, log) -> appended(log == null ? new ArrayDeque<>() : log, traffic));
   }

   @Override
   public TrafficHistory history(TeamSpaceId teamSpaceId) {
      Deque<ReceivedTraffic> log = logs.get(teamSpaceId);
      if (log == null) {
         return TrafficHistory.empty();
      }
      synchronized (log) {
         return new TrafficHistory(List.copyOf(log));
      }
   }

   @Override
   public void forgetBefore(TeamSpaceId teamSpaceId, Instant oldestKept) {
      logs.computeIfPresent(teamSpaceId, (team, log) -> forgotten(log, oldestKept));
   }

   private static Deque<ReceivedTraffic> forgotten(Deque<ReceivedTraffic> log, Instant oldestKept) {
      synchronized (log) {
         log.removeIf(traffic -> traffic.receivedAt().isBefore(oldestKept));
      }
      return log;
   }

   private Deque<ReceivedTraffic> appended(Deque<ReceivedTraffic> log, ReceivedTraffic traffic) {
      synchronized (log) {
         log.addLast(traffic);
         while (log.size() > limit) {
            log.removeFirst();
         }
      }
      return log;
   }
}
