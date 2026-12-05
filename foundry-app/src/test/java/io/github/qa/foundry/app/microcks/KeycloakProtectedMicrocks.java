package io.github.qa.foundry.app.microcks;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.app.shared.SharedKeycloak;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;

/**
 * A Microcks protected by a real Keycloak, both in containers and shared by the
 * whole test JVM ({@link SharedKeycloak}), to prove the read-only service
 * account of Foundry (E1.1, §11 Tests): realm {@code microcks}
 * ({@code keycloak/microcks-realm.json}) holds the confidential client
 * {@code foundry-reader} with the client-credentials grant and the role
 * {@code user} of {@code microcks-app}; its access tokens live 5 seconds and
 * Keycloak records each token it issues or refuses ({@code CLIENT_LOGIN},
 * {@code CLIENT_LOGIN_ERROR}). Microcks (JVM uber image, Keycloak enabled)
 * checks every bearer token against that realm. The realm's front-end URL is
 * {@code http://keycloak:<port>}, so a token taken from the test machine has
 * the issuer Microcks expects.
 */
final class KeycloakProtectedMicrocks {
   private static final int PAGE = 1000;
   static final String CLIENT = "foundry-reader";
   static final String SECRET = "foundry-reader-secret";
   static final Duration TOKEN_LIFESPAN = Duration.ofSeconds(5);

   private static final ObjectMapper JSON = new ObjectMapper();
   private static final HttpClient HTTP = HttpClient.newHttpClient();

   private KeycloakProtectedMicrocks() {
   }

   /** The base URL of the protected Microcks. */
   static URI microcks() {
      return URI.create(SharedKeycloak.protectedMicrocks().getHttpEndpoint());
   }

   /**
    * The token endpoint of realm {@code microcks}, as Foundry is configured with
    * it.
    */
   static URI tokenEndpoint() {
      return keycloak("/realms/microcks/protocol/openid-connect/token");
   }

   /**
    * How many events of this type Keycloak recorded for {@code foundry-reader},
    * read page after page: Keycloak answers at most one page of {@value #PAGE}
    * events, which a long test run outgrows.
    */
   static int events(String type) {
      String admin = token(keycloak("/realms/master/protocol/openid-connect/token"),
            "grant_type=password&client_id=admin-cli&username=admin&password=admin");
      int count = 0;
      int page;
      do {
         page = json(HttpRequest.newBuilder(keycloak(
               "/admin/realms/microcks/events?client=" + CLIENT + "&type=" + type + "&first=" + count + "&max=" + PAGE))
               .header("Authorization", "Bearer " + admin).GET().build()).size();
         count += page;
      } while (page == PAGE);
      return count;
   }

   /** The status Microcks answers to a read sent without any token. */
   static int anonymousStatus(String path) {
      try {
         return HTTP.send(HttpRequest.newBuilder(URI.create(microcks() + path)).GET().build(),
               HttpResponse.BodyHandlers.discarding()).statusCode();
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      } catch (InterruptedException e) {
         Thread.currentThread().interrupt();
         throw new IllegalStateException(e);
      }
   }

   private static URI keycloak(String path) {
      return URI.create(SharedKeycloak.localUrl() + path);
   }

   private static String token(URI endpoint, String form) {
      return json(HttpRequest.newBuilder(endpoint).header("Content-Type", "application/x-www-form-urlencoded")
            .POST(HttpRequest.BodyPublishers.ofString(form)).build()).path("access_token").asText();
   }

   private static JsonNode json(HttpRequest request) {
      try {
         return JSON.readTree(HTTP.send(request, HttpResponse.BodyHandlers.ofString()).body());
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      } catch (InterruptedException e) {
         Thread.currentThread().interrupt();
         throw new IllegalStateException(e);
      }
   }
}
