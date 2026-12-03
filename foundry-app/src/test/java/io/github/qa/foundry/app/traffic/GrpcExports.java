package io.github.qa.foundry.app.traffic;

import io.vertx.core.MultiMap;
import io.vertx.core.Vertx;
import io.vertx.core.buffer.Buffer;
import io.vertx.core.http.HttpClient;
import io.vertx.core.http.HttpClientOptions;
import io.vertx.core.http.HttpMethod;
import io.vertx.core.http.HttpVersion;
import io.vertx.core.http.RequestOptions;
import java.util.Base64;
import java.util.Optional;
import java.util.concurrent.TimeUnit;

/**
 * What a Collector's {@code otlp} exporter sends Foundry's gRPC receiver in the
 * integration tests (E2.1): the gRPC call {@code TraceService/Export} over
 * HTTP/2 without TLS, its one message prefixed by its compressed flag and its
 * length, with a team token.
 */
final class GrpcExports {
   static final String EXPORT = "/opentelemetry.proto.collector.trace.v1.TraceService/Export";
   static final int OK = 0;
   static final int INVALID_ARGUMENT = 3;
   static final int RESOURCE_EXHAUSTED = 8;
   static final int UNIMPLEMENTED = 12;
   static final int UNAVAILABLE = 14;
   static final int UNAUTHENTICATED = 16;

   private GrpcExports() {
   }

   /** The answer of a call: its HTTP status, gRPC status, message and details. */
   record Answer(int httpStatus, int grpcStatus, String message, Optional<byte[]> details, Buffer body) {
   }

   /** One framed message, plain. */
   static Buffer framed(byte[] message) {
      return framed(false, message.length, message);
   }

   /** A prefix, its compressed flag and declared length, then these bytes. */
   static Buffer framed(boolean compressed, long length, byte[] bytes) {
      return Buffer.buffer().appendByte((byte) (compressed ? 1 : 0)).appendUnsignedInt(length).appendBytes(bytes);
   }

   /**
    * Calls Export with this token and body, and these more header names and
    * values.
    */
   static Answer export(Vertx vertx, int port, String token, Buffer body, String... headers) {
      HttpClient client = vertx.createHttpClient(
            new HttpClientOptions().setProtocolVersion(HttpVersion.HTTP_2).setHttp2ClearTextUpgrade(false));
      try {
         return client
               .request(
                     new RequestOptions().setMethod(HttpMethod.POST).setHost("localhost").setPort(port).setURI(EXPORT))
               .compose(request -> {
                  request.putHeader("content-type", "application/grpc").putHeader("te", "trailers");
                  Optional.ofNullable(token).ifPresent(value -> request.putHeader("x-foundry-token", value));
                  for (int index = 0; index + 1 < headers.length; index += 2) {
                     request.putHeader(headers[index], headers[index + 1]);
                  }
                  return request.send(body);
               }).compose(response -> response.body().map(received -> {
                  MultiMap status = response.headers().contains("grpc-status")
                        ? response.headers()
                        : response.trailers();
                  return new Answer(response.statusCode(), Integer.parseInt(status.get("grpc-status")),
                        Optional.ofNullable(status.get("grpc-message")).orElse(""),
                        Optional.ofNullable(status.get("grpc-status-details-bin"))
                              .map(details -> Base64.getDecoder().decode(details)),
                        received);
               })).toCompletionStage().toCompletableFuture().get(30, TimeUnit.SECONDS);
      } catch (Exception e) {
         throw new IllegalStateException(e);
      } finally {
         client.close();
      }
   }
}
