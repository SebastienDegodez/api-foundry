package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.traffic.command.ForgetExpiredTraffic;
import io.github.qa.foundry.application.traffic.command.ForgetExpiredTrafficHandler;
import io.github.qa.foundry.application.traffic.command.IngestTraces;
import io.github.qa.foundry.application.traffic.command.IngestTracesHandler;
import io.github.qa.foundry.application.traffic.command.TrafficTokenRefused;
import io.github.qa.foundry.application.traffic.port.TracesNotReadable;
import io.github.qa.foundry.application.traffic.port.TracesTooLarge;
import io.github.qa.foundry.application.traffic.port.TrafficTokens;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.quarkus.runtime.ShutdownEvent;
import io.quarkus.runtime.StartupEvent;
import io.vertx.core.Future;
import io.vertx.core.Vertx;
import io.vertx.core.http.HttpClosedException;
import io.vertx.core.http.HttpMethod;
import io.vertx.core.http.HttpServer;
import io.vertx.core.http.HttpServerOptions;
import io.vertx.core.http.HttpServerRequest;
import jakarta.enterprise.event.Observes;
import jakarta.inject.Singleton;
import java.io.IOException;
import java.util.Optional;
import java.util.concurrent.TimeUnit;
import org.jboss.logging.Logger;

/**
 * The OTLP receiver of Foundry (E2.1): its own HTTP server, on
 * {@code foundry.otlp.http.port} (4318), apart from the web page and its OIDC
 * sign-in, answering {@code POST /v1/traces} in the protobuf encoding of OTLP
 * ({@code application/x-protobuf}, gzip or not), as any standard Collector's
 * {@code otlphttp} exporter sends it. The {@code x-foundry-token} header
 * designates the team space (E2.7). Its input is untrusted
 * ({@link OtlpLimits}): before a byte of the body is read, another path, 404;
 * another media type or encoding, 415; no declared {@code Content-Length}, 411;
 * one over the limit, 413; no token or one no administrator issued, 401; more
 * exports at once than allowed, or more bytes than the in-flight budget, in all
 * or for one team space ({@link OtlpSlots}), 429 with {@code Retry-After}, so
 * that the Collector retries. Its connections are bounded in number, per remote
 * address and in how long they may wait before a request
 * ({@link OtlpConnections}); it speaks HTTP/1.1 only. A body that does not
 * arrive whole within the read timeout, 408, its slot freed; a gzip body that
 * inflates past its limit, or an export of more spans or attributes than one
 * may hold, 413; a payload that is not an OTLP export, 400. The body is
 * inflated and parsed off the event loop, as it is read. It never answers 500
 * on what a sender sent. A successful export answers an empty
 * {@code ExportTraceServiceResponse}. Every ten minutes, each team space
 * forgets the traffic its retention no longer keeps.
 */
@Singleton
public class OtlpReceiver {
   static final String TRACES = "/v1/traces";
   static final String TOKEN_HEADER = "x-foundry-token";
   private static final Logger LOG = Logger.getLogger(OtlpReceiver.class);
   private static final String PROTOBUF = "application/x-protobuf";
   private static final long FORGET_EVERY_MILLISECONDS = TimeUnit.MINUTES.toMillis(10);

   private final Vertx vertx;
   private final IngestTracesHandler ingestTraces;
   private final ForgetExpiredTrafficHandler forgetExpiredTraffic;
   private final TrafficTokens tokens;
   private final OtlpLimits limits;
   private final OtlpSlots slots;
   private final OtlpConnections connections;
   private volatile HttpServer server;
   private volatile long housekeeping = -1;

   public OtlpReceiver(Vertx vertx, IngestTracesHandler ingestTraces, ForgetExpiredTrafficHandler forgetExpiredTraffic,
         TrafficTokens tokens, OtlpLimits limits) {
      this.vertx = vertx;
      this.ingestTraces = ingestTraces;
      this.forgetExpiredTraffic = forgetExpiredTraffic;
      this.tokens = tokens;
      this.limits = limits;
      this.slots = new OtlpSlots(limits);
      this.connections = new OtlpConnections(vertx, limits);
   }

   void start(@Observes StartupEvent started) throws Exception {
      HttpServerOptions options = new HttpServerOptions().setIdleTimeout(2 * limits.readTimeoutSeconds())
            .setIdleTimeoutUnit(TimeUnit.SECONDS).setHttp2ClearTextEnabled(false);
      server = vertx.createHttpServer(options).connectionHandler(connections::opened).requestHandler(this::receive)
            .listen(limits.port(), limits.host()).toCompletionStage().toCompletableFuture().get(30, TimeUnit.SECONDS);
      housekeeping = vertx.setPeriodic(FORGET_EVERY_MILLISECONDS, tick -> forget());
      LOG.infof("OTLP receiver listening on %s:%d%s", limits.host(), server.actualPort(), TRACES);
   }

   void stop(@Observes ShutdownEvent stopped) {
      vertx.cancelTimer(housekeeping);
      Optional.ofNullable(server).ifPresent(HttpServer::close);
   }

   /** The port the receiver listens on, the one it was given unless it was 0. */
   public int port() {
      return server.actualPort();
   }

   /** The exports being read now, for the tests of the slots. */
   int exporting() {
      return slots.exporting();
   }

   /** The connections open now, for the tests of the connections. */
   int connections() {
      return connections.open();
   }

   private void receive(HttpServerRequest request) {
      connections.requested(request);
      Optional<OtlpAnswer> refused = OtlpRequest.refusal(request, limits, tokens);
      if (refused.isPresent()) {
         refused.get().send(request);
         return;
      }
      Optional<TeamSpaceId> teamSpace = OtlpRequest.teamSpace(request, tokens);
      if (teamSpace.isEmpty()) {
         OtlpAnswer.unauthorized().send(request);
         return;
      }
      long reservation = OtlpRequest.reservation(request, limits);
      if (!slots.take(teamSpace.get(), reservation)) {
         OtlpAnswer.busy().send(request);
         return;
      }
      OtlpRequest.body(vertx, request, limits).compose(body -> ingest(request, body))
            .recover(failure -> Future.succeededFuture(answer(failure))).onComplete(done -> {
               slots.release(teamSpace.get(), reservation);
               done.result().send(request);
            });
   }

   private Future<OtlpAnswer> ingest(HttpServerRequest request, byte[] body) {
      String token = request.getHeader(TOKEN_HEADER);
      boolean gzip = OtlpRequest.gzip(request);
      long inflationLimit = OtlpRequest.inflationLimit(request, limits);
      return vertx.executeBlocking(() -> {
         ingestTraces.handle(new IngestTraces(token, OtlpRequest.payload(body, gzip, inflationLimit)));
         return OtlpAnswer.accepted();
      }, false);
   }

   private void forget() {
      vertx.executeBlocking(() -> {
         forgetExpiredTraffic.handle(new ForgetExpiredTraffic());
         return null;
      }, false).onFailure(failure -> LOG.warn("Expired traffic not forgotten", failure));
   }

   private static OtlpAnswer answer(Throwable failure) {
      if (failure instanceof TrafficTokenRefused) {
         return OtlpAnswer.unauthorized();
      }
      if (failure instanceof PayloadTooLarge || failure instanceof TracesTooLarge) {
         return OtlpAnswer.tooLarge();
      }
      if (failure instanceof ReadTimeout) {
         return OtlpAnswer.timeout();
      }
      if (failure instanceof HttpClosedException) {
         return OtlpAnswer.timeout();
      }
      if (failure instanceof TracesNotReadable || failure instanceof IOException) {
         return OtlpAnswer.badRequest("Not an OTLP trace export");
      }
      LOG.error("OTLP export not received", failure);
      return OtlpAnswer.unavailable();
   }

   static boolean isProtobuf(String contentType) {
      return contentType != null && contentType.split(";", 2)[0].strip().equalsIgnoreCase(PROTOBUF);
   }

   static boolean isTracesExport(HttpServerRequest request) {
      return TRACES.equals(request.path()) && request.method() == HttpMethod.POST;
   }
}
