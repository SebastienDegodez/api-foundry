package io.github.qa.foundry.app.traffic;

import io.vertx.core.buffer.Buffer;
import io.vertx.core.http.HttpServerRequest;

/**
 * An answer of the OTLP receiver: its status, and a short text for the
 * Collector's log, or the empty {@code ExportTraceServiceResponse} of an
 * accepted export.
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

   /** The answer to a request whose body could not be read. */
   static OtlpAnswer of(Throwable failure) {
      return failure instanceof PayloadTooLarge ? tooLarge() : badRequest("The export could not be read");
   }

   void send(HttpServerRequest request) {
      var response = request.response().setStatusCode(status);
      if (status == 429 || status == 503) {
         response.putHeader("Retry-After", RETRY_AFTER_SECONDS);
      }
      if (status == 200) {
         response.putHeader("Content-Type", "application/x-protobuf").end(Buffer.buffer());
         return;
      }
      response.putHeader("Content-Type", "text/plain; charset=utf-8").end(text).onComplete(sent -> {
         if (status == 413) {
            request.connection().close();
         }
      });
   }
}
