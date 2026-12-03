package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.traffic.command.IngestTraces;
import io.github.qa.foundry.application.traffic.command.IngestTracesHandler;
import io.github.qa.foundry.application.traffic.command.TrafficTokenRefused;
import io.github.qa.foundry.application.traffic.port.TracesNotReadable;
import io.quarkus.runtime.ShutdownEvent;
import io.quarkus.runtime.StartupEvent;
import io.vertx.core.Vertx;
import io.vertx.core.buffer.Buffer;
import io.vertx.core.http.HttpMethod;
import io.vertx.core.http.HttpServer;
import io.vertx.core.http.HttpServerRequest;
import jakarta.enterprise.event.Observes;
import jakarta.inject.Singleton;
import java.util.Optional;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.atomic.AtomicInteger;
import org.jboss.logging.Logger;

/**
 * The OTLP receiver of Foundry (E2.1): its own HTTP server, on
 * {@code foundry.otlp.http.port} (4318), apart from the web page and its OIDC
 * sign-in, answering {@code POST /v1/traces} in the protobuf encoding of OTLP
 * ({@code application/x-protobuf}, gzip or not), as any standard Collector's
 * {@code otlphttp} exporter sends it. The {@code x-foundry-token} header
 * designates the team space (E2.7). Its input is untrusted: a request over
 * {@code max-request-size}, or that inflates over
 * {@code max-decompressed-size}, is refused 413 before it is read; a payload
 * that is not an OTLP export, 400; another media type or encoding, 415; no
 * token or an unknown one, 401; more than {@code max-concurrent-exports}
 * exports at once, 429 with {@code Retry-After}, so that the Collector retries
 * (E2.1). It never answers 500 on what a sender sent. A successful export
 * answers an empty {@code ExportTraceServiceResponse}.
 */
@Singleton
public class OtlpReceiver {
   static final String TRACES = "/v1/traces";
   static final String TOKEN_HEADER = "x-foundry-token";
   private static final Logger LOG = Logger.getLogger(OtlpReceiver.class);
   private static final String PROTOBUF = "application/x-protobuf";

   private final Vertx vertx;
   private final IngestTracesHandler ingestTraces;
   private final OtlpLimits limits;
   private final AtomicInteger exporting = new AtomicInteger();
   private volatile HttpServer server;

   public OtlpReceiver(Vertx vertx, IngestTracesHandler ingestTraces, OtlpLimits limits) {
      this.vertx = vertx;
      this.ingestTraces = ingestTraces;
      this.limits = limits;
   }

   void start(@Observes StartupEvent started) throws Exception {
      server = vertx.createHttpServer().requestHandler(this::receive).listen(limits.port(), limits.host())
            .toCompletionStage().toCompletableFuture().get(30, TimeUnit.SECONDS);
      LOG.infof("OTLP receiver listening on %s:%d%s", limits.host(), server.actualPort(), TRACES);
   }

   void stop(@Observes ShutdownEvent stopped) {
      Optional.ofNullable(server).ifPresent(HttpServer::close);
   }

   /** The port the receiver listens on, the one it was given unless it was 0. */
   public int port() {
      return server.actualPort();
   }

   private void receive(HttpServerRequest request) {
      Optional<OtlpAnswer> refused = OtlpRequest.refusal(request, limits);
      if (refused.isPresent()) {
         refused.get().send(request);
         return;
      }
      if (exporting.incrementAndGet() > limits.concurrentExports()) {
         exporting.decrementAndGet();
         OtlpAnswer.busy().send(request);
         return;
      }
      OtlpRequest.body(request, limits).onComplete(read -> {
         if (read.failed()) {
            exporting.decrementAndGet();
            OtlpAnswer.of(read.cause()).send(request);
            return;
         }
         ingest(request, read.result());
      });
   }

   private void ingest(HttpServerRequest request, Buffer payload) {
      String token = request.getHeader(TOKEN_HEADER);
      vertx.executeBlocking(() -> {
         ingestTraces.handle(new IngestTraces(token, payload.getBytes()));
         return OtlpAnswer.accepted();
      }, false).recover(failure -> io.vertx.core.Future.succeededFuture(answer(failure))).onComplete(done -> {
         exporting.decrementAndGet();
         done.result().send(request);
      });
   }

   private static OtlpAnswer answer(Throwable failure) {
      if (failure instanceof TrafficTokenRefused) {
         return OtlpAnswer.unauthorized();
      }
      if (failure instanceof TracesNotReadable) {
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
