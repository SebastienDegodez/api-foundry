package io.github.qa.foundry.infrastructure.ai;

import static org.junit.jupiter.api.Assertions.assertArrayEquals;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.nio.ByteBuffer;
import java.util.List;
import java.util.Optional;
import java.util.concurrent.Flow;
import org.junit.jupiter.api.Test;

/**
 * The body of an AI endpoint's answer, read up to its bound (E4.5, story #57):
 * beyond it, nothing more is read and the body is none.
 */
class BoundedBodyTest {
   @Test
   void aBodyWithinItsBoundIsReadWhole() {
      BoundedBody body = new BoundedBody(8);
      Subscription subscription = new Subscription();
      body.onSubscribe(subscription);

      body.onNext(List.of(ByteBuffer.wrap("{\"1\":".getBytes()), ByteBuffer.wrap("2}".getBytes())));
      body.onNext(List.of(ByteBuffer.wrap("\n".getBytes())));
      body.onComplete();

      assertArrayEquals("{\"1\":2}\n".getBytes(), body.getBody().toCompletableFuture().join().orElseThrow());
      assertEquals(false, subscription.cancelled);
   }

   @Test
   void aBodyBeyondItsBoundIsNoneAndItsReadingStops() {
      BoundedBody body = new BoundedBody(8);
      Subscription subscription = new Subscription();
      body.onSubscribe(subscription);

      body.onNext(List.of(ByteBuffer.wrap("12345678".getBytes()), ByteBuffer.wrap("9".getBytes())));
      body.onNext(List.of(ByteBuffer.wrap("more".getBytes())));
      body.onComplete();

      assertEquals(Optional.empty(), body.getBody().toCompletableFuture().join());
      assertTrue(subscription.cancelled);
   }

   @Test
   void aBodyCutByAnErrorIsNone() {
      BoundedBody body = new BoundedBody(8);
      body.onSubscribe(new Subscription());

      body.onNext(List.of(ByteBuffer.wrap("{".getBytes())));
      body.onError(new java.io.IOException("reset"));

      assertEquals(Optional.empty(), body.getBody().toCompletableFuture().join());
   }

   /** A subscription that notes its cancellation. */
   private static final class Subscription implements Flow.Subscription {
      private boolean cancelled;

      @Override
      public void request(long count) {
         // Every byte is pushed by the test.
      }

      @Override
      public void cancel() {
         cancelled = true;
      }
   }
}
