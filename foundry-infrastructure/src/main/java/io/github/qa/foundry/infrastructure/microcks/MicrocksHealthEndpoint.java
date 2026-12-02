package io.github.qa.foundry.infrastructure.microcks;

import java.io.IOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;

/**
 * Asks Microcks whether it answers, through its {@code /api/health} endpoint.
 * Foundry only reads it: a Microcks outage never reaches Foundry's own probes
 * (PRD §11 Innocuité).
 */
public final class MicrocksHealthEndpoint {
   private final HttpClient client;
   private final HttpRequest request;

   public MicrocksHealthEndpoint(URI microcks, Duration timeout) {
      this.client = HttpClient.newBuilder().connectTimeout(timeout).build();
      this.request = HttpRequest.newBuilder(new MicrocksAddress(microcks).of("/api/health")).timeout(timeout).GET()
            .build();
   }

   /**
    * @return whether Microcks answered with a success status within the timeout
    */
   public boolean answers() {
      try {
         int status = client.send(request, HttpResponse.BodyHandlers.discarding()).statusCode();
         return status >= 200 && status < 300;
      } catch (IOException unreachable) {
         return false;
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
         return false;
      }
   }
}
