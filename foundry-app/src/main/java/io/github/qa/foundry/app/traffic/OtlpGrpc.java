package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.traffic.port.TrafficTokens;
import io.vertx.core.Future;
import io.vertx.core.Promise;
import io.vertx.core.Vertx;
import io.vertx.core.buffer.Buffer;
import io.vertx.core.http.HttpMethod;
import io.vertx.core.http.HttpServerRequest;
import io.vertx.core.http.HttpVersion;
import java.util.Optional;

/**
 * Reads an OTLP gRPC call within its bounds (E2.1, §11 Innocuité), as a
 * Collector's {@code otlp} exporter makes it: HTTP/2,
 * {@code POST /opentelemetry.proto.collector.trace.v1.TraceService/Export},
 * {@code application/grpc}, one message prefixed by its compressed flag and its
 * length (5 bytes), plain or gzip ({@code grpc-encoding}). What refuses it
 * before a byte of its message is read: its version, path and method, media
 * type, compression and token; then the length of its one message, within
 * {@code max-request-size}, read from its prefix before the message is.
 */
final class OtlpGrpc {
   static final String EXPORT = "/opentelemetry.proto.collector.trace.v1.TraceService/Export";
   private static final int PREFIX = 5;
   private static final String GZIP = "gzip";
   private static final String IDENTITY = "identity";

   private OtlpGrpc() {
   }

   /**
    * The prefix of the one message of a call: compressed or not, its length, the
    * bytes read past it, and when the read timeout of the whole call ends.
    */
   record Frame(boolean compressed, long length, Buffer rest, long deadlineMilliseconds) {
   }

   /**
    * Whether the request is HTTP/2, as every gRPC call is: else answered in HTTP.
    */
   static boolean http2(HttpServerRequest request) {
      return request.version() == HttpVersion.HTTP_2;
   }

   /** Why the call is refused before its message is read, if it is. */
   static Optional<OtlpAnswer> refusal(HttpServerRequest request, TrafficTokens tokens) {
      if (!EXPORT.equals(request.path()) || request.method() != HttpMethod.POST) {
         return Optional.of(OtlpAnswer.notFound());
      }
      if (!grpc(request.getHeader("content-type")) || !knownCompression(request)) {
         return Optional.of(OtlpAnswer.unsupported());
      }
      if (OtlpRequest.teamSpace(request, tokens).isEmpty()) {
         return Optional.of(OtlpAnswer.unauthorized());
      }
      return Optional.empty();
   }

   /** Why the call is refused once its prefix is read, if it is. */
   static Optional<OtlpAnswer> refusal(HttpServerRequest request, Frame frame, OtlpLimits limits) {
      if (frame.length() > limits.maxRequestSize()) {
         return Optional.of(OtlpAnswer.tooLarge());
      }
      if (frame.compressed() && !gzip(request)) {
         return Optional.of(OtlpAnswer.badRequest("A compressed message without grpc-encoding gzip"));
      }
      return Optional.empty();
   }

   /** The bytes the message holds once read and inflated, reserved before. */
   static long reservation(Frame frame, OtlpLimits limits) {
      return frame.length() + (frame.compressed() ? OtlpRequest.inflationLimit(frame.length(), limits) : 0);
   }

   static long inflationLimit(Frame frame, OtlpLimits limits) {
      return OtlpRequest.inflationLimit(frame.length(), limits);
   }

   /**
    * The prefix of the call's message, the request paused once it is read; fails
    * with {@link NotOneMessage} when the call ends before it, with
    * {@link ReadTimeout} when it does not arrive in time.
    */
   static Future<Frame> prefix(Vertx vertx, HttpServerRequest request, OtlpLimits limits) {
      Promise<Frame> read = Promise.promise();
      Buffer head = Buffer.buffer();
      long timeout = limits.readTimeoutSeconds() * 1000L;
      long deadline = System.currentTimeMillis() + timeout;
      long timer = vertx.setTimer(timeout, late -> read.tryFail(new ReadTimeout()));
      request.handler(chunk -> {
         head.appendBuffer(chunk);
         if (head.length() >= PREFIX && !read.future().isComplete()) {
            request.pause();
            read.tryComplete(
                  new Frame(head.getByte(0) != 0, head.getUnsignedInt(1), head.slice(PREFIX, head.length()), deadline));
         }
      });
      request.exceptionHandler(read::tryFail);
      request.endHandler(ended -> read.tryFail(new NotOneMessage()));
      return read.future().onComplete(done -> vertx.cancelTimer(timer));
   }

   /**
    * The message, read into one array of its length within what is left of the
    * call's read timeout, which its prefix started; fails with
    * {@link NotOneMessage} when the call holds less or more than that one message.
    */
   static Future<byte[]> message(Vertx vertx, HttpServerRequest request, Frame frame) {
      Promise<byte[]> read = Promise.promise();
      byte[] message = new byte[(int) frame.length()];
      int[] received = {0};
      long timer = vertx.setTimer(Math.max(1, frame.deadlineMilliseconds() - System.currentTimeMillis()),
            late -> read.tryFail(new ReadTimeout()));
      io.vertx.core.Handler<Buffer> append = chunk -> {
         if (received[0] + chunk.length() > message.length) {
            read.tryFail(new NotOneMessage());
            return;
         }
         chunk.getBytes(0, chunk.length(), message, received[0]);
         received[0] += chunk.length();
      };
      append.handle(frame.rest());
      request.handler(append);
      request.exceptionHandler(read::tryFail);
      request.endHandler(ended -> {
         if (received[0] == message.length) {
            read.tryComplete(message);
         }
         read.tryFail(new NotOneMessage());
      });
      request.resume();
      return read.future().onComplete(done -> vertx.cancelTimer(timer));
   }

   static boolean gzip(HttpServerRequest request) {
      return GZIP.equalsIgnoreCase(compression(request));
   }

   private static boolean grpc(String contentType) {
      String mediaType = Optional.ofNullable(contentType).map(type -> type.split(";", 2)[0].strip()).orElse("");
      return mediaType.equalsIgnoreCase("application/grpc") || mediaType.equalsIgnoreCase("application/grpc+proto");
   }

   private static boolean knownCompression(HttpServerRequest request) {
      String compression = compression(request);
      return compression.isEmpty() || GZIP.equalsIgnoreCase(compression) || IDENTITY.equalsIgnoreCase(compression);
   }

   private static String compression(HttpServerRequest request) {
      return Optional.ofNullable(request.getHeader("grpc-encoding")).map(String::strip).orElse("");
   }

   /** A call that holds not exactly one whole message. */
   static final class NotOneMessage extends RuntimeException {
      NotOneMessage() {
         super("A gRPC Export call holds one whole message", null, false, false);
      }
   }
}
