package io.github.qa.foundry.app.traffic;

import io.vertx.core.Vertx;
import io.vertx.core.http.HttpConnection;
import io.vertx.core.http.HttpServerRequest;
import io.vertx.core.net.SocketAddress;
import java.util.Map;
import java.util.Optional;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.atomic.AtomicInteger;

/**
 * The connections of the OTLP receiver (E2.1, §11 Innocuité): at most
 * {@code max-connections} open, at most {@code max-connections-per-address}
 * from one remote address, beyond closed as soon as accepted. Each connection
 * must deliver the headers of a request within the read timeout of its opening,
 * and, kept alive, of the end of the previous answer, else it is closed: a
 * client that sends nothing, or a byte at a time, never holds a connection
 * longer, and no client can keep the others' Collectors out.
 */
final class OtlpConnections {
   private final Vertx vertx;
   private final OtlpLimits limits;
   private final AtomicInteger open = new AtomicInteger();
   private final Map<String, Integer> fromAddress = new ConcurrentHashMap<>();
   private final Map<HttpConnection, Long> deadlines = new ConcurrentHashMap<>();

   OtlpConnections(Vertx vertx, OtlpLimits limits) {
      this.vertx = vertx;
      this.limits = limits;
   }

   /** A connection was accepted: kept within the bounds, awaiting a request. */
   void opened(HttpConnection connection) {
      String address = address(connection);
      if (!admitted(address)) {
         connection.close();
         return;
      }
      connection.closeHandler(closed -> {
         release(address);
         Optional.ofNullable(deadlines.remove(connection)).ifPresent(vertx::cancelTimer);
      });
      awaitRequest(connection);
   }

   /**
    * The headers of a request arrived: no deadline while it is read (the read
    * timeout of its body bounds it) and answered; the next request is awaited once
    * it is answered.
    */
   void requested(HttpServerRequest request) {
      HttpConnection connection = request.connection();
      Optional.ofNullable(deadlines.remove(connection)).ifPresent(vertx::cancelTimer);
      request.response().endHandler(answered -> awaitRequest(connection));
   }

   /** The connections open now, for the tests of the bounds. */
   int open() {
      return open.get();
   }

   private boolean admitted(String address) {
      if (open.incrementAndGet() > limits.maxConnections()) {
         open.decrementAndGet();
         return false;
      }
      if (fromAddress.merge(address, 1, Integer::sum) > limits.maxConnectionsPerAddress()) {
         release(address);
         return false;
      }
      return true;
   }

   private void release(String address) {
      fromAddress.computeIfPresent(address, (same, count) -> count == 1 ? null : count - 1);
      open.decrementAndGet();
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
