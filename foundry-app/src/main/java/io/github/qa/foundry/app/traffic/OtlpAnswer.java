package io.github.qa.foundry.app.traffic;

import io.vertx.core.buffer.Buffer;
import io.vertx.core.http.HttpServerRequest;

/**
 * An answer of the OTLP receiver: its status, and a short text for the
 * Collector's log, or the empty {@code ExportTraceServiceResponse} of an
 * accepted export. An answer sent before the request was read whole closes the
 * connection, so that the rest of it is never read.
 */
record OtlpAnswer(int status, String text) {
   static final String RETRY_AFTER_SECONDS = "1";

   static OtlpAnswer accepted() {
      return new OtlpAnswer(200, "");
   }

   static OtlpAnswer badRequest(String reason) {
      return new OtlpAnswer(400, reason);
   }

   static OtlpAnswer unauthorized() {
      return new OtlpAnswer(401, "The x-foundry-token header names no team space");
   }

   static OtlpAnswer notFound() {
      return new OtlpAnswer(404, "Foundry receives OTLP traces on POST /v1/traces");
   }

   static OtlpAnswer timeout() {
      return new OtlpAnswer(408, "The export did not arrive in time");
   }

   static OtlpAnswer lengthRequired() {
      return new OtlpAnswer(411, "Foundry reads an export whose Content-Length is declared");
   }

   static OtlpAnswer tooLarge() {
      return new OtlpAnswer(413, "The export is larger than Foundry reads");
   }

   static OtlpAnswer unsupported() {
      return new OtlpAnswer(415, "Foundry reads OTLP in protobuf, plain or gzip");
   }

   static OtlpAnswer busy() {
      return new OtlpAnswer(429, "Foundry receives too many exports at once: retry");
   }

   static OtlpAnswer unavailable() {
      return new OtlpAnswer(503, "Foundry could not keep the export: retry");
   }

   void send(HttpServerRequest request) {
      var response = request.response();
      if (response.ended() || response.closed()) {
         return;
      }
      response.setStatusCode(status);
      if (status == 429 || status == 503) {
         response.putHeader("Retry-After", RETRY_AFTER_SECONDS);
      }
      if (status == 200) {
         response.putHeader("Content-Type", "application/x-protobuf").end(Buffer.buffer());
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
}
