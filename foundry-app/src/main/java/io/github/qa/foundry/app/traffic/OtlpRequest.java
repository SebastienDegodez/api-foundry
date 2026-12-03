package io.github.qa.foundry.app.traffic;

import io.vertx.core.Future;
import io.vertx.core.Promise;
import io.vertx.core.buffer.Buffer;
import io.vertx.core.http.HttpServerRequest;
import java.io.ByteArrayInputStream;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.util.Optional;
import java.util.zip.GZIPInputStream;

/**
 * Reads an OTLP request within its bounds: what refuses it before its body is
 * read, then its body, inflated when gzip, never past the receiver's limits.
 */
final class OtlpRequest {
   private static final String GZIP = "gzip";
   private static final String IDENTITY = "identity";

   private OtlpRequest() {
   }

   /** Why the request is refused before its body is read, if it is. */
   static Optional<OtlpAnswer> refusal(HttpServerRequest request, OtlpLimits limits) {
      if (!OtlpReceiver.isTracesExport(request)) {
         return Optional.of(OtlpAnswer.notFound());
      }
      if (!OtlpReceiver.isProtobuf(request.getHeader("Content-Type")) || !knownEncoding(request)) {
         return Optional.of(OtlpAnswer.unsupported());
      }
      if (declaredLength(request) > limits.maxRequestSize()) {
         return Optional.of(OtlpAnswer.tooLarge());
      }
      if (request.getHeader(OtlpReceiver.TOKEN_HEADER) == null) {
         return Optional.of(OtlpAnswer.unauthorized());
      }
      return Optional.empty();
   }

   /**
    * The body, inflated when gzip; fails with {@link PayloadTooLarge} past the
    * limits, without reading further.
    */
   static Future<Buffer> body(HttpServerRequest request, OtlpLimits limits) {
      Promise<Buffer> read = Promise.promise();
      Buffer body = Buffer.buffer();
      request.handler(chunk -> {
         if (body.length() + chunk.length() > limits.maxRequestSize()) {
            read.tryFail(new PayloadTooLarge());
            request.pause();
            return;
         }
         body.appendBuffer(chunk);
      });
      request.exceptionHandler(read::tryFail);
      request.endHandler(ended -> read.tryComplete(body));
      return read.future()
            .map(raw -> GZIP.equalsIgnoreCase(encoding(request)) ? inflated(raw, limits.maxDecompressedSize()) : raw);
   }

   private static Buffer inflated(Buffer compressed, int limit) {
      try (InputStream gzip = new GZIPInputStream(new ByteArrayInputStream(compressed.getBytes()))) {
         ByteArrayOutputStream inflated = new ByteArrayOutputStream();
         byte[] chunk = new byte[8192];
         int count = gzip.read(chunk);
         while (count >= 0) {
            if (inflated.size() + count > limit) {
               throw new PayloadTooLarge();
            }
            inflated.write(chunk, 0, count);
            count = gzip.read(chunk);
         }
         return Buffer.buffer(inflated.toByteArray());
      } catch (IOException notGzip) {
         throw new UncheckedIOException(notGzip);
      }
   }

   private static boolean knownEncoding(HttpServerRequest request) {
      String encoding = encoding(request);
      return encoding.isEmpty() || GZIP.equalsIgnoreCase(encoding) || IDENTITY.equalsIgnoreCase(encoding);
   }

   private static String encoding(HttpServerRequest request) {
      return Optional.ofNullable(request.getHeader("Content-Encoding")).map(String::strip).orElse("");
   }

   private static long declaredLength(HttpServerRequest request) {
      try {
         return Optional.ofNullable(request.getHeader("Content-Length")).map(Long::parseLong).orElse(0L);
      } catch (NumberFormatException notANumber) {
         return Long.MAX_VALUE;
      }
   }
}
