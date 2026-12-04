package io.github.qa.foundry.infrastructure.ai;

import java.io.ByteArrayOutputStream;
import java.net.http.HttpResponse;
import java.nio.ByteBuffer;
import java.util.List;
import java.util.Optional;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.CompletionStage;
import java.util.concurrent.Flow;

/**
 * The body of an answer of an AI endpoint, read up to a bound (E4.5): beyond
 * it, the rest is not read, the exchange is cancelled and the body is none, as
 * is the body of an answer that is not a 200, never read.
 */
final class BoundedBody implements HttpResponse.BodySubscriber<Optional<byte[]>> {
   private final int longest;
   private final ByteArrayOutputStream read = new ByteArrayOutputStream();
   private final CompletableFuture<Optional<byte[]>> body = new CompletableFuture<>();
   private Flow.Subscription subscription;

   BoundedBody(int longest) {
      this.longest = longest;
   }

   /** The bounded body of a 200; none, unread, for any other status. */
   static HttpResponse.BodyHandler<Optional<byte[]>> handler(int longest) {
      return response -> {
         if (response.statusCode() != 200) {
            return HttpResponse.BodySubscribers.replacing(Optional.empty());
         }
         return new BoundedBody(longest);
      };
   }

   @Override
   public CompletionStage<Optional<byte[]>> getBody() {
      return body;
   }

   @Override
   public void onSubscribe(Flow.Subscription given) {
      subscription = given;
      given.request(Long.MAX_VALUE);
   }

   @Override
   public void onNext(List<ByteBuffer> buffers) {
      if (body.isDone()) {
         return;
      }
      buffers.forEach(this::append);
      if (read.size() > longest) {
         subscription.cancel();
         body.complete(Optional.empty());
      }
   }

   @Override
   public void onError(Throwable failure) {
      body.complete(Optional.empty());
   }

   @Override
   public void onComplete() {
      body.complete(Optional.of(read.toByteArray()));
   }

   /** Keeps at most one byte beyond the bound: enough to tell it was passed. */
   private void append(ByteBuffer buffer) {
      byte[] bytes = new byte[Math.min(buffer.remaining(), Math.max(0, longest + 1 - read.size()))];
      buffer.get(bytes);
      read.write(bytes, 0, bytes.length);
   }
}
