package io.github.qa.foundry.app.traffic;

import io.vertx.core.Handler;
import io.vertx.core.Vertx;
import io.vertx.core.http.HttpConnection;
import io.vertx.core.http.HttpServerRequest;
import io.vertx.core.net.SocketAddress;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.atomic.AtomicBoolean;

/**
 * The connections of the OTLP receiver (E2.1, §11 Innocuité): at most
 * {@code max-connections} open, at most {@code max-connections-per-address}
 * from one remote address, beyond closed as soon as accepted. Each connection
 * must deliver the headers of a request within the read timeout of its opening,
 * and, kept alive, of the end of the previous answer, else it is closed: a
 * client that sends nothing, or a byte at a time, never holds a connection
 * longer, and no client can keep the others' Collectors out. The HTTP and gRPC
 * servers share them.
 */
final class OtlpConnections {
   private final Vertx vertx;
   private final OtlpLimits limits;
   private final ConnectionCount count;
   private final Map<HttpConnection, Long> deadlines = new ConcurrentHashMap<>();
   private final Map<HttpConnection, Integer> requests = new ConcurrentHashMap<>();
   private final Set<HttpConnection> live = ConcurrentHashMap.newKeySet();

   OtlpConnections(Vertx vertx, OtlpLimits limits) {
      this.vertx = vertx;
      this.limits = limits;
      this.count = new ConnectionCount(limits.maxConnections(), limits.maxConnectionsPerAddress());
   }

   /** A connection was accepted: kept within the bounds, awaiting a request. */
   void opened(HttpConnection connection) {
      String address = address(connection);
      if (!count.admitted(address)) {
         connection.close();
         return;
      }
      live.add(connection);
      connection.closeHandler(closed -> {
         live.remove(connection);
         count.released(address);
         requests.remove(connection);
         Optional.ofNullable(deadlines.remove(connection)).ifPresent(vertx::cancelTimer);
      });
      awaitRequest(connection);
   }

   /**
    * The headers of a request arrived: no deadline while it, or another request of
    * the same HTTP/2 connection, is read (the read timeout of its body bounds it)
    * and answered; the next request is awaited once all are answered or closed,
    * each counted out once: a stream its client resets is never answered, and must
    * not keep its connection from its deadline.
    */
   void requested(HttpServerRequest request) {
      HttpConnection connection = request.connection();
      Optional.ofNullable(deadlines.remove(connection)).ifPresent(vertx::cancelTimer);
      requests.merge(connection, 1, Integer::sum);
      AtomicBoolean counted = new AtomicBoolean();
      Handler<Void> finished = over -> {
         if (counted.compareAndSet(false, true)) {
            finished(connection);
         }
      };
      request.response().endHandler(finished).closeHandler(finished);
   }

   private void finished(HttpConnection connection) {
      Integer left = requests.computeIfPresent(connection, (same, count) -> count <= 1 ? null : count - 1);
      if (left == null && live.contains(connection)) {
         awaitRequest(connection);
      }
   }

   /** The connections open now, for the tests of the bounds. */
   int open() {
      return count.open();
   }

   private void awaitRequest(HttpConnection connection) {
      long timer = vertx.setTimer(limits.readTimeoutSeconds() * 1000L, late -> {
         deadlines.remove(connection);
         connection.close();
      });
      Optional.ofNullable(deadlines.put(connection, timer)).ifPresent(vertx::cancelTimer);
   }

   private static String address(HttpConnection connection) {
      return Optional.ofNullable(connection.remoteAddress()).map(SocketAddress::hostAddress).orElse("");
   }
}
