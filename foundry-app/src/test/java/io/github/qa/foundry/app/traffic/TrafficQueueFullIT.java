package io.github.qa.foundry.app.traffic;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.traffic.command.KeepQueuedTraces;
import io.github.qa.foundry.application.traffic.command.KeepQueuedTracesHandler;
import io.github.qa.foundry.application.traffic.port.QueuedTraces;
import io.github.qa.foundry.application.traffic.port.TrafficQueue;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.SpanAttributes;
import io.github.qa.foundry.domain.traffic.SpanKind;
import io.github.qa.foundry.domain.traffic.Spans;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.vertx.core.Vertx;
import jakarta.inject.Inject;
import java.net.http.HttpResponse;
import java.time.Duration;
import java.time.Instant;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.Collections;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * A full queue between reception and keeping (E2.1, NFR-004; FR-201, AC-02):
 * the replica's queue holds its 4 096 spans (its default
 * {@code foundry.traffic.queue-spans}), so a Collector's export is refused at
 * once, 429 with {@code Retry-After: 1} over HTTP, {@code UNAVAILABLE} with a
 * {@code RetryInfo} of 1 s over gRPC, quickly, so that it never waits on
 * Foundry; once the queue is emptied, the same export is received.
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class TrafficQueueFullIT {
   private static final int CAPACITY = 4_096;
   private static final int ANSWERS = 20;
   private static final Duration FAST = Duration.ofMillis(50);

   @Inject
   OtlpReceiver receiver;

   @Inject
   TrafficQueue queue;

   @Inject
   KeepQueuedTracesHandler keepQueuedTraces;

   @Inject
   Vertx vertx;

   // AC-02 — Saturation signalée à l'émetteur (FR-201, NFR-004)
   @Test
   void AC02_aFullQueueRefusesQuicklyWithARetryDelayAndTheSameExportIsReceivedOnceItIsEmptied() throws Exception {
      byte[] session = OtlpExports.session();
      fill();
      try {
         List<Long> answered = new ArrayList<>();
         for (int index = 0; index < ANSWERS; index++) {
            long start = System.nanoTime();
            HttpResponse<String> http = OtlpExports.export(receiver.port(), OtlpExports.PAYMENTS_TOKEN, session);
            answered.add(System.nanoTime() - start);
            assertEquals(List.of(429, Optional.of("1")),
                  List.of(http.statusCode(), http.headers().firstValue("Retry-After")));

            start = System.nanoTime();
            GrpcExports.Answer grpc = GrpcExports.export(vertx, receiver.grpcPort(), OtlpExports.PAYMENTS_TOKEN,
                  GrpcExports.framed(session));
            answered.add(System.nanoTime() - start);
            assertEquals(GrpcExports.UNAVAILABLE, grpc.grpcStatus());
            // RetryInfo { retry_delay: Duration { seconds: 1 } }
            assertTrue(TrafficEncodingsApiIT.contains(grpc.details().orElseThrow(), new byte[]{0x0A, 0x02, 0x08, 0x01}),
                  Arrays.toString(grpc.details().orElseThrow()));
         }
         answered.sort(Long::compare);
         Duration percentile95 = Duration.ofNanos(answered.get(answered.size() * 95 / 100));
         assertTrue(percentile95.compareTo(FAST) < 0, "p95 of the refusals: " + percentile95);
      } finally {
         empty();
      }

      assertEquals(200, OtlpExports.export(receiver.port(), OtlpExports.PAYMENTS_TOKEN, session).statusCode());
   }

   /**
    * Fills the queue with one export of claims-team's database spans, ignored when
    * kept, once the receiver kept what it had queued.
    */
   private void fill() throws InterruptedException {
      Instant deadline = Instant.now().plusSeconds(10);
      QueuedTraces full = new QueuedTraces(new TeamSpaceId("claims-team"), new Spans(Collections.nCopies(CAPACITY,
            new Span(SpanKind.CLIENT, new SpanAttributes(Map.of("db.system.name", "postgresql"))))));
      OtlpExports.kept();
      while (!queue.offer(full)) {
         assertTrue(Instant.now().isBefore(deadline), "the queue never emptied");
         Thread.sleep(50);
      }
   }

   private void empty() {
      while (keepQueuedTraces.handle(new KeepQueuedTraces()).isPresent()) {
         Thread.onSpinWait();
      }
   }
}
