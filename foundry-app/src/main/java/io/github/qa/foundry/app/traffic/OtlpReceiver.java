package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.traffic.command.ForgetExpiredTraffic;
import io.github.qa.foundry.application.traffic.command.ForgetExpiredTrafficHandler;
import io.github.qa.foundry.application.traffic.command.IngestTraces;
import io.github.qa.foundry.application.traffic.command.IngestTracesHandler;
import io.github.qa.foundry.application.traffic.command.KeepQueuedTraces;
import io.github.qa.foundry.application.traffic.command.KeepQueuedTracesHandler;
import io.github.qa.foundry.application.traffic.command.TrafficQueueFull;
import io.github.qa.foundry.application.traffic.command.TrafficReceptionSwitchedOff;
import io.github.qa.foundry.application.traffic.command.TrafficTokenRefused;
import io.github.qa.foundry.application.traffic.port.TraceEncoding;
import io.github.qa.foundry.application.traffic.port.TracesNotReadable;
import io.github.qa.foundry.application.traffic.port.TracesTooLarge;
import io.github.qa.foundry.application.traffic.port.TrafficTokens;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.quarkus.runtime.ShutdownEvent;
import io.quarkus.runtime.StartupEvent;
import io.vertx.core.AsyncResult;
import io.vertx.core.Future;
import io.vertx.core.Handler;
import io.vertx.core.Vertx;
import io.vertx.core.http.HttpClosedException;
import io.vertx.core.http.HttpMethod;
import io.vertx.core.http.Http2Settings;
import io.vertx.core.http.HttpServer;
import io.vertx.core.http.HttpServerOptions;
import io.vertx.core.http.HttpServerRequest;
import io.vertx.core.http.StreamResetException;
import jakarta.enterprise.event.Observes;
import jakarta.inject.Singleton;
import java.io.IOException;
import java.util.Optional;
import java.util.concurrent.TimeUnit;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import org.jboss.logging.Logger;

/**
 * The OTLP receiver of Foundry (E2.1): two servers of its own, apart from the
 * web page and its OIDC sign-in. On {@code foundry.otlp.http.port} (4318),
 * HTTP/1.1 only, {@code POST /v1/traces} in the protobuf encoding of OTLP
 * ({@code application/x-protobuf}) or its JSON encoding
 * ({@code application/json}), gzip or not, as any standard Collector's
 * {@code otlphttp} exporter sends it; on {@code foundry.otlp.grpc.port} (4317),
 * HTTP/2 without TLS, the gRPC method {@code TraceService/Export}, as its
 * {@code otlp} exporter calls it ({@link OtlpGrpc}). The
 * {@code x-foundry-token} header designates the team space (E2.7). Its input is
 * untrusted ({@link OtlpLimits}), the same bounds for both servers, which share
 * them: before a byte of the body is read, another path, 404
 * ({@code UNIMPLEMENTED}); another media type or encoding, 415; no declared
 * {@code Content-Length}, 411; one, or a gRPC message length, over the limit,
 * 413 ({@code RESOURCE_EXHAUSTED}); no token or one no administrator issued,
 * 401 ({@code UNAUTHENTICATED}); more exports at once than allowed, or more
 * bytes than the in-flight budget, in all or for one team space
 * ({@link OtlpSlots}), 429 with {@code Retry-After} ({@code UNAVAILABLE} with a
 * {@code RetryInfo}), so that the Collector retries. Its connections are
 * bounded in number, per remote address and in how long they may wait before a
 * request ({@link OtlpConnections}). A body that does not arrive whole within
 * the read timeout, 408, its slot freed; a gzip body that inflates past its
 * limit, or an export of more spans or attributes than one may hold, 413; a
 * payload that is not an OTLP export, 400. The body is inflated and parsed off
 * the event loop, as it is read, and its spans queued ({@code IngestTraces}): a
 * full queue, 429, a team space that switched its reception off, 503 (E2.5),
 * each with its delay. It answers as soon as the export is queued, then keeps
 * it off the event loop ({@code KeepQueuedTraces}), the export's bytes reserved
 * until then. It never answers 500 on what a sender sent. Every ten minutes,
 * each team space forgets the traffic its retention no longer keeps.
 */
@Singleton
public class OtlpReceiver {
   static final String TRACES = "/v1/traces";
   static final String TOKEN_HEADER = "x-foundry-token";
   private static final Logger LOG = Logger.getLogger(OtlpReceiver.class);
   private static final long FORGET_EVERY_MILLISECONDS = TimeUnit.MINUTES.toMillis(10);
   private static final int MOST_HEADER_BYTES = 16_384;

   private final Vertx vertx;
   private final IngestTracesHandler ingestTraces;
   private final KeepQueuedTracesHandler keepQueuedTraces;
   private final ForgetExpiredTrafficHandler forgetExpiredTraffic;
   private final TrafficTokens tokens;
   private final OtlpLimits limits;
   private final int grpcPort;
   private final OtlpSlots slots;
   private final OtlpConnections connections;
   private volatile HttpServer server;
   private volatile HttpServer grpcServer;
   private volatile long housekeeping = -1;

   public OtlpReceiver(Vertx vertx, IngestTracesHandler ingestTraces, KeepQueuedTracesHandler keepQueuedTraces,
         ForgetExpiredTrafficHandler forgetExpiredTraffic, TrafficTokens tokens, OtlpLimits limits,
         @ConfigProperty(name = "foundry.otlp.grpc.port", defaultValue = "4317") int grpcPort) {
      this.vertx = vertx;
      this.ingestTraces = ingestTraces;
      this.keepQueuedTraces = keepQueuedTraces;
      this.forgetExpiredTraffic = forgetExpiredTraffic;
      this.tokens = tokens;
      this.limits = limits;
      this.grpcPort = grpcPort;
      this.slots = new OtlpSlots(limits);
      this.connections = new OtlpConnections(vertx, limits);
   }

   void start(@Observes StartupEvent started) throws Exception {
      HttpServerOptions options = new HttpServerOptions().setIdleTimeout(2 * limits.readTimeoutSeconds())
            .setIdleTimeoutUnit(TimeUnit.SECONDS).setHttp2ClearTextEnabled(false);
      server = listen(options, this::receive, limits.port());
      HttpServerOptions grpcOptions = new HttpServerOptions().setIdleTimeout(2 * limits.readTimeoutSeconds())
            .setIdleTimeoutUnit(TimeUnit.SECONDS).setHttp2ClearTextEnabled(true).setInitialSettings(new Http2Settings()
                  .setMaxConcurrentStreams(limits.concurrentExports()).setMaxHeaderListSize(MOST_HEADER_BYTES));
      grpcServer = listen(grpcOptions, this::call, grpcPort);
      housekeeping = vertx.setPeriodic(FORGET_EVERY_MILLISECONDS, tick -> forget());
      LOG.infof("OTLP receiver listening on %s:%d%s (HTTP) and %s:%d (gRPC)", limits.host(), server.actualPort(),
            TRACES, limits.host(), grpcServer.actualPort());
   }

   void stop(@Observes ShutdownEvent stopped) {
      vertx.cancelTimer(housekeeping);
      Optional.ofNullable(server).ifPresent(HttpServer::close);
      Optional.ofNullable(grpcServer).ifPresent(HttpServer::close);
   }

   /**
    * The port the HTTP receiver listens on, the one it was given unless it was 0.
    */
   public int port() {
      return server.actualPort();
   }

   /**
    * The port the gRPC receiver listens on, the one it was given unless it was 0.
    */
   public int grpcPort() {
      return grpcServer.actualPort();
   }

   /** The exports being read or queued now, for the tests of the slots. */
   int exporting() {
      return slots.exporting();
   }

   /** The connections open now, for the tests of the connections. */
   int connections() {
      return connections.open();
   }

   private HttpServer listen(HttpServerOptions options, Handler<HttpServerRequest> handler, int port) throws Exception {
      return vertx.createHttpServer(options).connectionHandler(connections::opened).requestHandler(handler)
            .listen(port, limits.host()).toCompletionStage().toCompletableFuture().get(30, TimeUnit.SECONDS);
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
      Export export = new Export(teamSpace.get(), reservation, request.getHeader(TOKEN_HEADER),
            OtlpRequest.traceEncoding(request).orElseThrow());
      boolean gzip = OtlpRequest.gzip(request);
      long inflationLimit = OtlpRequest.inflationLimit(request, limits);
      OtlpRequest.body(vertx, request, limits).compose(body -> ingest(export, body, gzip, inflationLimit))
            .onComplete(done -> answered(export, done).send(request));
   }

   private void call(HttpServerRequest request) {
      connections.requested(request);
      if (!OtlpGrpc.http2(request)) {
         OtlpAnswer.unsupported().send(request);
         return;
      }
      Optional<OtlpAnswer> refused = OtlpGrpc.refusal(request, tokens);
      if (refused.isPresent()) {
         refused.get().sendGrpc(request);
         return;
      }
      Optional<TeamSpaceId> teamSpace = OtlpRequest.teamSpace(request, tokens);
      if (teamSpace.isEmpty()) {
         OtlpAnswer.unauthorized().sendGrpc(request);
         return;
      }
      String token = request.getHeader(TOKEN_HEADER);
      OtlpGrpc.prefix(vertx, request, limits).onComplete(prefixed -> {
         if (prefixed.failed()) {
            answer(prefixed.cause()).sendGrpc(request);
            return;
         }
         OtlpGrpc.Frame frame = prefixed.result();
         Optional<OtlpAnswer> refusedFrame = OtlpGrpc.refusal(request, frame, limits);
         if (refusedFrame.isPresent()) {
            refusedFrame.get().sendGrpc(request);
            return;
         }
         long reservation = OtlpGrpc.reservation(frame, limits);
         if (!slots.take(teamSpace.get(), reservation)) {
            OtlpAnswer.busy().sendGrpc(request);
            return;
         }
         Export export = new Export(teamSpace.get(), reservation, token, TraceEncoding.PROTOBUF);
         OtlpGrpc.message(vertx, request, frame)
               .compose(message -> ingest(export, message, frame.compressed(), OtlpGrpc.inflationLimit(frame, limits)))
               .onComplete(done -> answered(export, done).sendGrpc(request));
      });
   }

   /**
    * One export admitted: its team space, the bytes it reserved, its token and
    * encoding.
    */
   private record Export(TeamSpaceId teamSpace, long reservation, String token, TraceEncoding encoding) {
   }

   /**
    * The export's spans read and queued off the event loop; once queued, kept off
    * the event loop too, its reservation freed then.
    */
   private Future<OtlpAnswer> ingest(Export export, byte[] body, boolean gzip, long inflationLimit) {
      return vertx.executeBlocking(
            () -> ingestTraces.handle(
                  new IngestTraces(export.token(), export.encoding(), OtlpRequest.payload(body, gzip, inflationLimit))),
            false).map(queued -> {
               keep(export);
               return OtlpAnswer.accepted();
            });
   }

   /**
    * The answer to an export; its reservation freed at once when it was not
    * queued.
    */
   private OtlpAnswer answered(Export export, AsyncResult<OtlpAnswer> done) {
      if (done.succeeded()) {
         return done.result();
      }
      slots.release(export.teamSpace(), export.reservation());
      return answer(done.cause());
   }

   /**
    * Keeps the oldest queued export, then frees this export's reservation: one
    * keeping per export queued, so that every reservation is freed once, failed or
    * not.
    */
   private void keep(Export export) {
      vertx.executeBlocking(() -> keepQueuedTraces.handle(new KeepQueuedTraces()), false).onComplete(kept -> {
         slots.release(export.teamSpace(), export.reservation());
         if (kept.failed()) {
            LOG.warn("A queued OTLP export was not kept", kept.cause());
         }
      });
   }

   private void forget() {
      vertx.executeBlocking(() -> {
         forgetExpiredTraffic.handle(new ForgetExpiredTraffic());
         return null;
      }, false).onFailure(failure -> LOG.warn("Expired traffic not forgotten", failure));
   }

   static OtlpAnswer answer(Throwable failure) {
      if (failure instanceof TrafficTokenRefused) {
         return OtlpAnswer.unauthorized();
      }
      if (failure instanceof TrafficQueueFull full) {
         return OtlpAnswer.busy(full.retryAfter().toSeconds());
      }
      if (failure instanceof TrafficReceptionSwitchedOff switchedOff) {
         return OtlpAnswer.switchedOff(switchedOff.retryAfter().toSeconds());
      }
      if (failure instanceof PayloadTooLarge || failure instanceof TracesTooLarge) {
         return OtlpAnswer.tooLarge();
      }
      if (failure instanceof ReadTimeout) {
         return OtlpAnswer.timeout();
      }
      if (failure instanceof HttpClosedException || failure instanceof StreamResetException) {
         LOG.debug("OTLP export closed or reset by its sender", failure);
         return OtlpAnswer.timeout();
      }
      if (failure instanceof OtlpGrpc.NotOneMessage) {
         return OtlpAnswer.badRequest("Not one whole OTLP export message");
      }
      if (failure instanceof TracesNotReadable || failure instanceof IOException) {
         return OtlpAnswer.badRequest("Not an OTLP trace export");
      }
      LOG.error("OTLP export not received", failure);
      return OtlpAnswer.unavailable();
   }

   static boolean isTracesExport(HttpServerRequest request) {
      return TRACES.equals(request.path()) && request.method() == HttpMethod.POST;
   }
}
