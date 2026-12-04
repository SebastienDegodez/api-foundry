package io.github.qa.foundry.app.traffic;

import com.google.protobuf.util.JsonFormat;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.opentelemetry.proto.collector.trace.v1.ExportTraceServiceRequest;
import io.opentelemetry.proto.common.v1.AnyValue;
import io.opentelemetry.proto.common.v1.KeyValue;
import io.opentelemetry.proto.resource.v1.Resource;
import io.opentelemetry.proto.trace.v1.ResourceSpans;
import io.opentelemetry.proto.trace.v1.ScopeSpans;
import io.opentelemetry.proto.trace.v1.Span;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.io.UncheckedIOException;
import java.net.Socket;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.time.Duration;
import java.util.List;
import java.util.stream.IntStream;
import java.util.zip.GZIPOutputStream;

/**
 * What a Collector sends Foundry's OTLP receiver in the integration tests
 * (E2.1, E2.7): the recorded pastry session of {@code pastry-session.otlp.json}
 * (12 HTTP server spans of API Pastry, one of them without its response body,
 * and 30 database spans), encoded in protobuf, posted with a team token.
 */
final class OtlpExports {
   static final String SESSION = "reference/pastry-session/pastry-session.otlp.json";
   static final String PAYMENTS_TOKEN = "fdy_5b0e9c71d4a2e83f2a";
   static final String CLAIMS_TOKEN = "fdy_c1a1m5c1a1m5c1a1m5";
   static final String AUDIT_TOKEN = "fdy_aud1taud1taud1t0rder";
   static final String BINDING_TOKEN = "fdy_b1nd1ngb1nd1ngb1nd1ng";
   static final String ORDERS_TOKEN = "fdy_0rd3r50rd3r50rd3r5";
   static final String PROTOBUF = "application/x-protobuf";
   private static final HttpClient CLIENT = HttpClient.newBuilder().version(HttpClient.Version.HTTP_1_1)
         .connectTimeout(Duration.ofSeconds(10)).build();

   private OtlpExports() {
   }

   /** The recorded session as the JSON encoding of OTLP. */
   static String sessionJson() {
      try {
         return Files.readString(ReferenceDatasets.path(SESSION), StandardCharsets.UTF_8);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }

   /** The recorded session in the protobuf encoding of OTLP. */
   static byte[] session() {
      try {
         ExportTraceServiceRequest.Builder request = ExportTraceServiceRequest.newBuilder();
         JsonFormat.parser().merge(sessionJson(), request);
         return request.build().toByteArray();
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }

   /** One HTTP server span, its response body omitted when blank. */
   record ServerCall(String method, String path, int status, String responseBody) {
   }

   /**
    * An export of these HTTP server calls and of that many database query spans.
    */
   static byte[] export(List<ServerCall> calls, int databaseQueries) {
      ScopeSpans.Builder scope = ScopeSpans.newBuilder();
      calls.forEach(call -> scope.addSpans(Span.newBuilder().setName(call.method() + " " + call.path())
            .setKind(Span.SpanKind.SPAN_KIND_SERVER).addAllAttributes(attributes(call))));
      IntStream.range(0, databaseQueries).forEach(index -> scope.addSpans(Span.newBuilder().setName("SELECT orders")
            .setKind(Span.SpanKind.SPAN_KIND_CLIENT).addAttributes(text("db.system.name", "postgresql"))));
      return ExportTraceServiceRequest.newBuilder()
            .addResourceSpans(ResourceSpans.newBuilder()
                  .setResource(Resource.newBuilder().addAttributes(text("service.name", "orders-svc")))
                  .addScopeSpans(scope))
            .build().toByteArray();
   }

   /**
    * The HTTP server calls of one service, as its Collector names it, on that host
    * when given.
    */
   record ServiceCalls(String service, String host, List<ServerCall> calls) {
   }

   /**
    * An export of these services' calls: one resource per service, its
    * {@code service.name} on the resource as OpenTelemetry SDKs set it, its host
    * on each span ({@code server.address}) when given (E2.4).
    */
   static byte[] export(List<ServiceCalls> services) {
      ExportTraceServiceRequest.Builder request = ExportTraceServiceRequest.newBuilder();
      services.forEach(service -> {
         ScopeSpans.Builder scope = ScopeSpans.newBuilder();
         service.calls().forEach(call -> {
            List<KeyValue> attributes = new java.util.ArrayList<>(attributes(call));
            if (!service.host().isBlank()) {
               attributes.add(text("server.address", service.host()));
            }
            scope.addSpans(Span.newBuilder().setName(call.method() + " " + call.path())
                  .setKind(Span.SpanKind.SPAN_KIND_SERVER).addAllAttributes(attributes));
         });
         request.addResourceSpans(ResourceSpans.newBuilder()
               .setResource(Resource.newBuilder().addAttributes(text("service.name", service.service())))
               .addScopeSpans(scope));
      });
      return request.build().toByteArray();
   }

   /**
    * One HTTP server span with its query and request body when not blank, and its
    * response body, all JSON.
    */
   record BodyCall(String method, String path, String query, String requestBody, int status, String responseBody) {
   }

   /**
    * An export of one service's calls with their bodies (E2.2): its
    * {@code service.name} on the resource, each body in
    * {@code http.*.body.content} with its JSON content type.
    */
   static byte[] exportBodies(String service, List<BodyCall> calls) {
      ScopeSpans.Builder scope = ScopeSpans.newBuilder();
      calls.forEach(call -> {
         List<KeyValue> attributes = new java.util.ArrayList<>(
               attributes(new ServerCall(call.method(), call.path(), call.status(), call.responseBody())));
         if (!call.query().isBlank()) {
            attributes.add(text("url.query", call.query()));
         }
         if (!call.requestBody().isBlank()) {
            attributes.add(text("http.request.body.content", call.requestBody()));
            attributes.add(text("http.request.header.content-type", "application/json"));
         }
         scope.addSpans(Span.newBuilder().setName(call.method() + " " + call.path())
               .setKind(Span.SpanKind.SPAN_KIND_SERVER).addAllAttributes(attributes));
      });
      return ExportTraceServiceRequest.newBuilder()
            .addResourceSpans(ResourceSpans.newBuilder()
                  .setResource(Resource.newBuilder().addAttributes(text("service.name", service))).addScopeSpans(scope))
            .build().toByteArray();
   }

   private static List<KeyValue> attributes(ServerCall call) {
      List<KeyValue> attributes = new java.util.ArrayList<>(
            List.of(text("http.request.method", call.method()), text("url.path", call.path()),
                  KeyValue.newBuilder().setKey("http.response.status_code")
                        .setValue(AnyValue.newBuilder().setIntValue(call.status())).build(),
                  text("http.request.header.authorization", "Bearer secret-of-ines"),
                  text("http.response.header.content-type", "application/json")));
      if (!call.responseBody().isBlank()) {
         attributes.add(text("http.response.body.content", call.responseBody()));
      }
      return attributes;
   }

   private static KeyValue text(String key, String value) {
      return KeyValue.newBuilder().setKey(key).setValue(AnyValue.newBuilder().setStringValue(value)).build();
   }

   static byte[] gzip(byte[] content) {
      ByteArrayOutputStream compressed = new ByteArrayOutputStream();
      try (OutputStream gzip = new GZIPOutputStream(compressed)) {
         gzip.write(content);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
      return compressed.toByteArray();
   }

   /** Posts an export with the protobuf content type and this token. */
   static HttpResponse<String> export(int port, String token, byte[] body) {
      return post(port, "/v1/traces", body, "Content-Type", PROTOBUF, "x-foundry-token", token);
   }

   /** Posts a body to the receiver, with these header names and values. */
   static HttpResponse<String> post(int port, String path, byte[] body, String... headers) {
      HttpRequest.Builder request = HttpRequest.newBuilder(URI.create("http://localhost:" + port + path))
            .timeout(Duration.ofSeconds(30)).POST(HttpRequest.BodyPublishers.ofByteArray(body));
      if (headers.length > 0) {
         request.headers(headers);
      }
      try {
         HttpResponse<String> answer = CLIENT.send(request.build(), HttpResponse.BodyHandlers.ofString());
         if (answer.statusCode() == 200) {
            kept();
         }
         return answer;
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      } catch (InterruptedException e) {
         Thread.currentThread().interrupt();
         throw new IllegalStateException(e);
      }
   }

   /**
    * Waits until the exports answered are kept: the receiver answers once an
    * export is queued and keeps it right after, freeing its slot then; at most 5
    * s, the time stalled exports of other tests hold theirs.
    */
   static void kept() throws InterruptedException {
      OtlpReceiver receiver = io.quarkus.arc.Arc.container().instance(OtlpReceiver.class).get();
      java.time.Instant deadline = java.time.Instant.now().plusSeconds(5);
      while (receiver.exporting() > 0 && java.time.Instant.now().isBefore(deadline)) {
         Thread.sleep(20);
      }
   }

   /**
    * The status line the receiver answers to a request that only declares its
    * length, with this token, before any byte of its body is sent: what a client
    * exporting too much at once, or without a token, meets.
    */
   static String declaredLengthAnswer(int port, String token, long length) {
      try (Socket socket = stall(port, token, length)) {
         return statusLine(socket);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }

   static String declaredLengthAnswer(int port, long length) {
      return declaredLengthAnswer(port, PAYMENTS_TOKEN, length);
   }

   /**
    * The status line answered to a request that declares no length (chunked) and
    * sends only its head, so that an early answer cannot race a body still being
    * written.
    */
   static String chunkedAnswer(int port, String token) {
      try (Socket socket = new Socket("localhost", port)) {
         socket.setSoTimeout(10_000);
         String head = "POST /v1/traces HTTP/1.1\r\nHost: localhost\r\nContent-Type: " + PROTOBUF
               + "\r\nx-foundry-token: " + token + "\r\nTransfer-Encoding: chunked\r\n\r\n";
         socket.getOutputStream().write(head.getBytes(StandardCharsets.US_ASCII));
         socket.getOutputStream().flush();
         return statusLine(socket);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }

   /** A request that declares its length, sends ten bytes of it and stalls. */
   static Socket stall(int port, String token, long length) throws IOException {
      Socket socket = new Socket("localhost", port);
      socket.setSoTimeout(10_000);
      String head = "POST /v1/traces HTTP/1.1\r\nHost: localhost\r\nContent-Type: " + PROTOBUF + "\r\nx-foundry-token: "
            + token + "\r\nContent-Length: " + length + "\r\n\r\n";
      socket.getOutputStream().write(head.getBytes(StandardCharsets.US_ASCII));
      socket.getOutputStream().write(new byte[10]);
      socket.getOutputStream().flush();
      return socket;
   }

   /** A connection that sends nothing. */
   static Socket idle(int port) throws IOException {
      return new Socket(java.net.InetAddress.getByName("127.0.0.1"), port);
   }

   /** Whether the receiver closes that connection within this delay. */
   static boolean closedWithin(Socket socket, int milliseconds) throws IOException {
      socket.setSoTimeout(milliseconds);
      try {
         return socket.getInputStream().read() < 0;
      } catch (java.net.SocketTimeoutException stillOpen) {
         return false;
      } catch (java.net.SocketException reset) {
         return true;
      }
   }

   /** The status line the receiver answered on that connection. */
   static String statusLine(Socket socket) throws IOException {
      InputStream answer = socket.getInputStream();
      ByteArrayOutputStream line = new ByteArrayOutputStream();
      int read = answer.read();
      while (read >= 0 && read != '\r') {
         line.write(read);
         read = answer.read();
      }
      return line.toString(StandardCharsets.US_ASCII);
   }
}
