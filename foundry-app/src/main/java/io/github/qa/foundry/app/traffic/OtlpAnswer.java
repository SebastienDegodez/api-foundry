package io.github.qa.foundry.app.traffic;

import io.vertx.core.buffer.Buffer;
import io.vertx.core.http.HttpServerRequest;
import java.io.ByteArrayOutputStream;
import java.nio.charset.StandardCharsets;
import java.util.Base64;
import java.util.Map;

/**
 * An answer of the OTLP receiver: its HTTP status, a short text for the
 * Collector's log, and, for a refusal the Collector retries, how many seconds
 * it waits first. Over HTTP, an accepted export answers an empty
 * {@code ExportTraceServiceResponse} in the encoding of the request (protobuf,
 * or {@code {}} in JSON), a refusal its text and its {@code Retry-After}; over
 * gRPC, the status of its code, a refusal the Collector retries carrying a
 * {@code google.rpc.RetryInfo} of its delay, as OTLP asks. An answer sent
 * before the request was read whole closes the HTTP/1.1 connection, so that the
 * rest of it is never read.
 */
record OtlpAnswer(int status, String text, long retryAfterSeconds) {
   private static final long NO_RETRY = 0;
   private static final String RETRY_INFO = "type.googleapis.com/google.rpc.RetryInfo";
   /** The gRPC status code of each HTTP status the receiver answers. */
   private static final Map<Integer, Integer> GRPC_CODES = Map.of(200, 0, 400, 3, 401, 16, 404, 12, 408, 4, 411, 3, 413,
         8, 415, 12, 429, 14, 503, 14);
   private static final int GRPC_UNAVAILABLE = 14;

   static OtlpAnswer accepted() {
      return new OtlpAnswer(200, "", NO_RETRY);
   }

   static OtlpAnswer badRequest(String reason) {
      return new OtlpAnswer(400, reason, NO_RETRY);
   }

   static OtlpAnswer unauthorized() {
      return new OtlpAnswer(401, "The x-foundry-token header names no team space", NO_RETRY);
   }

   static OtlpAnswer notFound() {
      return new OtlpAnswer(404, "Foundry receives OTLP traces on POST /v1/traces and on the gRPC TraceService/Export",
            NO_RETRY);
   }

   static OtlpAnswer timeout() {
      return new OtlpAnswer(408, "The export did not arrive in time", NO_RETRY);
   }

   static OtlpAnswer lengthRequired() {
      return new OtlpAnswer(411, "Foundry reads an export whose Content-Length is declared", NO_RETRY);
   }

   static OtlpAnswer tooLarge() {
      return new OtlpAnswer(413, "The export is larger than Foundry reads", NO_RETRY);
   }

   static OtlpAnswer unsupported() {
      return new OtlpAnswer(415, "Foundry reads OTLP in protobuf or JSON, plain or gzip", NO_RETRY);
   }

   static OtlpAnswer busy() {
      return busy(1);
   }

   /** Too many exports at once, or a full queue: retry after that many seconds. */
   static OtlpAnswer busy(long retryAfterSeconds) {
      return new OtlpAnswer(429, "Foundry receives too many exports at once: retry", retryAfterSeconds);
   }

   /** The team space switched its reception off (E2.5). */
   static OtlpAnswer switchedOff(long retryAfterSeconds) {
      return new OtlpAnswer(503, "The reception of this team space is switched off", retryAfterSeconds);
   }

   static OtlpAnswer unavailable() {
      return new OtlpAnswer(503, "Foundry could not keep the export: retry", 1);
   }

   /** Sends the answer to an OTLP/HTTP request. */
   void send(HttpServerRequest request) {
      var response = request.response();
      if (response.ended() || response.closed()) {
         return;
      }
      response.setStatusCode(status);
      if (retryAfterSeconds > NO_RETRY) {
         response.putHeader("Retry-After", String.valueOf(retryAfterSeconds));
      }
      if (status == 200) {
         sendAccepted(request);
         return;
      }
      boolean unread = !request.isEnded();
      response.putHeader("Content-Type", "text/plain; charset=utf-8");
      if (unread) {
         response.putHeader("Connection", "close");
      }
      response.end(text).onComplete(sent -> {
         if (unread) {
            request.connection().close();
         }
      });
   }

   /**
    * Sends the answer to a gRPC call: an accepted export its empty response
    * message and the status {@code OK} in its trailers; a refusal its status in
    * the headers alone (Trailers-Only), its text percent-encoded, and its
    * {@code RetryInfo} when the Collector retries.
    */
   void sendGrpc(HttpServerRequest request) {
      var response = request.response();
      if (response.ended() || response.closed()) {
         return;
      }
      response.setStatusCode(200).putHeader("content-type", "application/grpc");
      int code = grpcCode();
      if (code == 0) {
         response.putTrailer("grpc-status", "0");
         response.end(Buffer.buffer(new byte[5]));
         return;
      }
      response.putHeader("grpc-status", String.valueOf(code)).putHeader("grpc-message", percentEncoded(text));
      if (code == GRPC_UNAVAILABLE && retryAfterSeconds > NO_RETRY) {
         response.putHeader("grpc-status-details-bin",
               Base64.getEncoder().withoutPadding().encodeToString(retryStatus(code)));
      }
      if (!request.isEnded()) {
         request.handler(unread -> {
         });
         request.resume();
      }
      response.end();
   }

   int grpcCode() {
      return GRPC_CODES.getOrDefault(status, GRPC_UNAVAILABLE);
   }

   private void sendAccepted(HttpServerRequest request) {
      if (OtlpRequest.json(request)) {
         request.response().putHeader("Content-Type", "application/json").end("{}");
         return;
      }
      request.response().putHeader("Content-Type", "application/x-protobuf").end(Buffer.buffer());
   }

   /**
    * A {@code google.rpc.Status} of this code and text whose details hold one
    * {@code google.rpc.RetryInfo} of the delay, in protobuf.
    */
   private byte[] retryStatus(int code) {
      byte[] duration = Protobuf.message().varint(1, retryAfterSeconds).bytes();
      byte[] retryInfo = Protobuf.message().field(1, duration).bytes();
      byte[] any = Protobuf.message().field(1, RETRY_INFO.getBytes(StandardCharsets.UTF_8)).field(2, retryInfo).bytes();
      return Protobuf.message().varint(1, code).field(2, text.getBytes(StandardCharsets.UTF_8)).field(3, any).bytes();
   }

   /** The text as gRPC writes a {@code grpc-message}: percent-encoded UTF-8. */
   static String percentEncoded(String text) {
      StringBuilder encoded = new StringBuilder();
      for (byte unit : text.getBytes(StandardCharsets.UTF_8)) {
         int value = unit & 0xff;
         boolean plain = value >= 0x20 && value <= 0x7e && value != '%';
         encoded.append(plain ? String.valueOf((char) value) : "%%%02X".formatted(value));
      }
      return encoded.toString();
   }

   /** Writes a protobuf message of varint and length-delimited fields. */
   private static final class Protobuf {
      private final ByteArrayOutputStream written = new ByteArrayOutputStream();

      static Protobuf message() {
         return new Protobuf();
      }

      Protobuf varint(int field, long value) {
         raw(field << 3);
         raw(value);
         return this;
      }

      Protobuf field(int field, byte[] value) {
         raw(field << 3 | 2);
         raw(value.length);
         written.writeBytes(value);
         return this;
      }

      byte[] bytes() {
         return written.toByteArray();
      }

      private void raw(long value) {
         long rest = value;
         while ((rest & ~0x7FL) != 0) {
            written.write((int) (rest & 0x7F) | 0x80);
            rest >>>= 7;
         }
         written.write((int) rest);
      }
   }
}
