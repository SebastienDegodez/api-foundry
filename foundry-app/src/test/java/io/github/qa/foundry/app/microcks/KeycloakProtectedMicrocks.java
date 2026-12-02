package io.github.qa.foundry.app.microcks;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.microcks.testcontainers.MicrocksContainer;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;
import org.testcontainers.containers.GenericContainer;
import org.testcontainers.containers.Network;
import org.testcontainers.containers.wait.strategy.Wait;
import org.testcontainers.utility.DockerImageName;
import org.testcontainers.utility.MountableFile;

/**
 * A Microcks protected by a real Keycloak, both in containers and started once
 * per test JVM, to prove the read-only service account of Foundry (E1.1, §11
 * Tests): realm {@code microcks} ({@code keycloak/microcks-realm.json}) holds
 * the confidential client {@code foundry-reader} with the client-credentials
 * grant and the role {@code user} of {@code microcks-app}; its access tokens
 * live 5 seconds and Keycloak records each token it issues or refuses
 * ({@code CLIENT_LOGIN}, {@code CLIENT_LOGIN_ERROR}). Microcks (JVM uber image,
 * Keycloak enabled) checks every bearer token against that realm. Keycloak's
 * front-end URL is fixed to {@code http://keycloak:8080}, so a token taken from
 * the test machine has the issuer Microcks expects.
 */
final class KeycloakProtectedMicrocks {
   static final String CLIENT = "foundry-reader";
   static final String SECRET = "foundry-reader-secret";
   static final Duration TOKEN_LIFESPAN = Duration.ofSeconds(5);

   private static final ObjectMapper JSON = new ObjectMapper();
   private static final HttpClient HTTP = HttpClient.newHttpClient();
   private static final Network NETWORK = Network.newNetwork();
   private static final GenericContainer<?> KEYCLOAK = new GenericContainer<>(
         DockerImageName.parse("keycloak/keycloak:26.2.5")).withNetwork(NETWORK).withNetworkAliases("keycloak")
         .withEnv("KC_BOOTSTRAP_ADMIN_USERNAME", "admin").withEnv("KC_BOOTSTRAP_ADMIN_PASSWORD", "admin")
         .withEnv("KC_HOSTNAME", "http://keycloak:8080")
         .withCopyFileToContainer(MountableFile.forClasspathResource("keycloak/microcks-realm.json"),
               "/opt/keycloak/data/import/microcks-realm.json")
         .withCommand("start-dev", "--import-realm").withExposedPorts(8080)
         .waitingFor(Wait.forHttp("/realms/microcks").forStatusCode(200).withStartupTimeout(Duration.ofMinutes(3)));
   private static final MicrocksContainer MICROCKS = new MicrocksContainer(DockerImageName
         .parse("microcks/microcks-uber:1.16.0").asCompatibleSubstituteFor("quay.io/microcks/microcks-uber"))
         .withNetwork(NETWORK).withEnv("KEYCLOAK_ENABLED", "true").withEnv("KEYCLOAK_URL", "http://keycloak:8080");

   private KeycloakProtectedMicrocks() {
   }

   static synchronized void start() {
      if (!KEYCLOAK.isRunning()) {
         KEYCLOAK.start();
      }
      if (!MICROCKS.isRunning()) {
         MICROCKS.start();
      }
   }

   /** The base URL of the protected Microcks. */
   static URI microcks() {
      start();
      return URI.create(MICROCKS.getHttpEndpoint());
   }

   /**
    * The token endpoint of realm {@code microcks}, as Foundry is configured with
    * it.
    */
   static URI tokenEndpoint() {
      start();
      return keycloak("/realms/microcks/protocol/openid-connect/token");
   }

   /**
    * How many events of this type Keycloak recorded for {@code foundry-reader}.
    */
   static int events(String type) {
      String admin = token(keycloak("/realms/master/protocol/openid-connect/token"),
            "grant_type=password&client_id=admin-cli&username=admin&password=admin");
      return json(HttpRequest
            .newBuilder(keycloak("/admin/realms/microcks/events?client=" + CLIENT + "&type=" + type + "&max=1000"))
            .header("Authorization", "Bearer " + admin).GET().build()).size();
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
      return URI.create("http://" + KEYCLOAK.getHost() + ":" + KEYCLOAK.getMappedPort(8080) + path);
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
