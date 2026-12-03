package io.github.qa.foundry.application.feature.trafficreception;

import io.github.qa.foundry.application.traffic.port.QueuedTraces;
import io.github.qa.foundry.application.traffic.port.TrafficQueue;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.QueueCapacity;
import io.github.qa.foundry.domain.traffic.QueuedSpans;
import io.github.qa.foundry.domain.traffic.SpanCount;
import java.util.ArrayDeque;
import java.util.Deque;
import java.util.Optional;

/**
 * In-memory double of the queue between reception and keeping: first in first
 * out, admitted by the domain's {@link QueueCapacity}, as the replica's queue
 * of foundry-infrastructure.
 */
final class InMemoryTrafficQueue implements TrafficQueue {
   /** The capacity of the scenarios that set none: the replica's default. */
   static final QueueCapacity CAPACITY = new QueueCapacity(new SpanCount(8_192));

   private final QueueCapacity capacity;
   private final Deque<QueuedTraces> queued = new ArrayDeque<>();
   private QueuedSpans spans = QueuedSpans.none();

   InMemoryTrafficQueue(QueueCapacity capacity) {
      this.capacity = capacity;
   }

   @Override
   public boolean offer(QueuedTraces traces) {
      if (!capacity.admits(spans, traces.teamSpaceId(), traces.spans().count())) {
         return false;
      }
      queued.addLast(traces);
      spans = spans.with(traces.teamSpaceId(), traces.spans().count());
      return true;
   }

   @Override
   public Optional<QueuedTraces> next() {
      Optional<QueuedTraces> oldest = Optional.ofNullable(queued.pollFirst());
      oldest.ifPresent(traces -> spans = spans.without(traces.teamSpaceId(), traces.spans().count()));
      return oldest;
   }

   /** The spans queued in all. */
   SpanCount all() {
      return spans.all();
   }

   SpanCount of(TeamSpaceId teamSpaceId) {
      return spans.of(teamSpaceId);
   }
}
