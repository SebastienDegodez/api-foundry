package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.traffic.port.TraceEncoding;
import io.github.qa.foundry.application.traffic.port.TrafficTokens;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.TrafficToken;
import io.github.qa.foundry.domain.traffic.TrafficTokenInvalid;
import io.vertx.core.Future;
import io.vertx.core.Promise;
import io.vertx.core.Vertx;
import io.vertx.core.http.HttpServerRequest;
import java.io.ByteArrayInputStream;
import java.io.FilterInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.util.Optional;
import java.util.zip.GZIPInputStream;

/**
 * Reads an OTLP/HTTP request within its bounds (E2.1, §11 Innocuité): what
 * refuses it before a byte of its body is read (its path and method, media
 * type, protobuf or JSON, and encoding, a declared {@code Content-Length}
 * within the limit, a token an administrator issued), then its body into one
 * array of the declared length, within the read timeout, then the stream the
 * reader parses, inflated as it is read when gzip, never past its inflation
 * limit.
 */
final class OtlpRequest {
   private static final String GZIP = "gzip";
   private static final String IDENTITY = "identity";
   private static final long LEAST_INFLATION = 1L << 20;
   private static final java.util.Map<String, TraceEncoding> MEDIA_TYPES = java.util.Map.of("application/x-protobuf",
         TraceEncoding.PROTOBUF, "application/json", TraceEncoding.JSON);

   private OtlpRequest() {
   }

   /** Why the request is refused before its body is read, if it is. */
   static Optional<OtlpAnswer> refusal(HttpServerRequest request, OtlpLimits limits, TrafficTokens tokens) {
      if (!OtlpReceiver.isTracesExport(request)) {
         return Optional.of(OtlpAnswer.notFound());
      }
      if (traceEncoding(request).isEmpty() || !knownEncoding(request)) {
         return Optional.of(OtlpAnswer.unsupported());
      }
      if (request.getHeader("Transfer-Encoding") != null || request.getHeader("Content-Length") == null) {
         return Optional.of(OtlpAnswer.lengthRequired());
      }
      if (declaredLength(request) > limits.maxRequestSize()) {
         return Optional.of(OtlpAnswer.tooLarge());
      }
      if (teamSpace(request, tokens).isEmpty()) {
         return Optional.of(OtlpAnswer.unauthorized());
      }
      return Optional.empty();
   }

   /**
    * The bytes the request holds once read and inflated, reserved before it is
    * read.
    */
   static long reservation(HttpServerRequest request, OtlpLimits limits) {
      return declaredLength(request) + (gzip(request) ? inflationLimit(request, limits) : 0);
   }

   /**
    * How far a gzip request may inflate: its size times the ratio, within the
    * limit.
    */
   static long inflationLimit(HttpServerRequest request, OtlpLimits limits) {
      return inflationLimit(declaredLength(request), limits);
   }

   /**
    * How far a gzip body of that length may inflate: its length times the ratio,
    * at least 1 MiB, within the limit.
    */
   static long inflationLimit(long length, OtlpLimits limits) {
      return Math.min(limits.maxDecompressedSize(), Math.max(LEAST_INFLATION, length * limits.maxInflationRatio()));
   }

   /**
    * The encoding of an OTLP/HTTP request by its media type: protobuf
    * ({@code application/x-protobuf}) or JSON ({@code application/json}), its
    * parameters ignored; none for another.
    */
   static Optional<TraceEncoding> traceEncoding(HttpServerRequest request) {
      String mediaType = Optional.ofNullable(request.getHeader("Content-Type"))
            .map(type -> type.split(";", 2)[0].strip().toLowerCase(java.util.Locale.ROOT)).orElse("");
      return Optional.ofNullable(MEDIA_TYPES.get(mediaType));
   }

   /** Whether an OTLP/HTTP request is in JSON, its answer then in JSON too. */
   static boolean json(HttpServerRequest request) {
      return traceEncoding(request).filter(TraceEncoding.JSON::equals).isPresent();
   }

   static boolean gzip(HttpServerRequest request) {
      return GZIP.equalsIgnoreCase(encoding(request));
   }

   /**
    * The body, read into one array of the declared length; fails with
    * {@link PayloadTooLarge} when more arrives, with {@link ReadTimeout} when it
    * does not arrive whole in time.
    */
   static Future<byte[]> body(Vertx vertx, HttpServerRequest request, OtlpLimits limits) {
      Promise<byte[]> read = Promise.promise();
      byte[] body = new byte[(int) declaredLength(request)];
      int[] received = {0};
      long timer = vertx.setTimer(limits.readTimeoutSeconds() * 1000L, late -> read.tryFail(new ReadTimeout()));
      request.handler(chunk -> {
         if (received[0] + chunk.length() > body.length) {
            read.tryFail(new PayloadTooLarge());
            return;
         }
         chunk.getBytes(0, chunk.length(), body, received[0]);
         received[0] += chunk.length();
      });
      request.exceptionHandler(read::tryFail);
      request.endHandler(ended -> read.tryComplete(body));
      return read.future().onComplete(done -> vertx.cancelTimer(timer));
   }

   /**
    * The stream the reader parses: the body, inflated as it is read when gzip,
    * failing with {@link PayloadTooLarge} past the inflation limit.
    */
   static InputStream payload(byte[] body, boolean gzip, long inflationLimit) throws IOException {
      InputStream raw = new ByteArrayInputStream(body);
      return gzip ? new Bounded(new GZIPInputStream(raw), inflationLimit) : raw;
   }

   /**
    * The team space the request's token designates; none for a token not issued.
    */
   static Optional<TeamSpaceId> teamSpace(HttpServerRequest request, TrafficTokens tokens) {
      String token = request.getHeader(OtlpReceiver.TOKEN_HEADER);
      try {
         return token == null ? Optional.empty() : tokens.teamSpaceOf(new TrafficToken(token));
      } catch (TrafficTokenInvalid notAToken) {
         return Optional.empty();
      }
   }

   static boolean knownEncoding(HttpServerRequest request) {
      String encoding = encoding(request);
      return encoding.isEmpty() || GZIP.equalsIgnoreCase(encoding) || IDENTITY.equalsIgnoreCase(encoding);
   }

   private static String encoding(HttpServerRequest request) {
      return Optional.ofNullable(request.getHeader("Content-Encoding")).map(String::strip).orElse("");
   }

   private static long declaredLength(HttpServerRequest request) {
      try {
         return Optional.ofNullable(request.getHeader("Content-Length")).map(String::strip).map(Long::parseLong)
               .filter(length -> length >= 0).orElse(Long.MAX_VALUE);
      } catch (NumberFormatException notANumber) {
         return Long.MAX_VALUE;
      }
   }

   /** A stream that refuses to give more than its limit. */
   private static final class Bounded extends FilterInputStream {
      private final long limit;
      private long count;

      Bounded(InputStream inflated, long limit) {
         super(inflated);
         this.limit = limit;
      }

      @Override
      public int read() throws IOException {
         int read = super.read();
         counted(read < 0 ? 0 : 1);
         return read;
      }

      @Override
      public int read(byte[] target, int offset, int length) throws IOException {
         int read = super.read(target, offset, length);
         counted(Math.max(read, 0));
         return read;
      }

      private void counted(int read) {
         count += read;
         if (count > limit) {
            throw new PayloadTooLarge();
         }
      }
   }
}
