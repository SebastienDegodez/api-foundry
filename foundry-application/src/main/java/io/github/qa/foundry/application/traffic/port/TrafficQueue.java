package io.github.qa.foundry.application.traffic.port;

import java.util.Optional;

/**
 * The bounded queue between the reception of exports and the keeping of their
 * exchanges (E2.1, §11 Scalabilité), first in first out, the spans it holds
 * bounded by a {@code QueueCapacity}.
 */
public interface TrafficQueue {
   /** Queues the export if the capacity admits it; whether it did. */
   boolean offer(QueuedTraces traces);

   /** Takes the oldest export out of the queue; none when it is empty. */
   Optional<QueuedTraces> next();
}
