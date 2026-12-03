package io.github.qa.foundry.app.traffic;

import com.google.protobuf.util.JsonFormat;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.opentelemetry.proto.collector.trace.v1.ExportTraceServiceRequest;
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
         return CLIENT.send(request.build(), HttpResponse.BodyHandlers.ofString());
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      } catch (InterruptedException e) {
         Thread.currentThread().interrupt();
         throw new IllegalStateException(e);
      }
   }

   /**
    * The status line the receiver answers to a request that only declares its
    * length, before any byte of its body is sent: what a client exporting too much
    * at once meets.
    */
   static String declaredLengthAnswer(int port, long length) {
      try (Socket socket = new Socket("localhost", port)) {
         socket.setSoTimeout(10_000);
         String head = "POST /v1/traces HTTP/1.1\r\nHost: localhost\r\nContent-Type: " + PROTOBUF
               + "\r\nx-foundry-token: " + PAYMENTS_TOKEN + "\r\nContent-Length: " + length + "\r\n\r\n";
         socket.getOutputStream().write(head.getBytes(StandardCharsets.US_ASCII));
         socket.getOutputStream().flush();
         InputStream answer = socket.getInputStream();
         ByteArrayOutputStream line = new ByteArrayOutputStream();
         int read = answer.read();
         while (read >= 0 && read != '\r') {
            line.write(read);
            read = answer.read();
         }
         return line.toString(StandardCharsets.US_ASCII);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }
}
