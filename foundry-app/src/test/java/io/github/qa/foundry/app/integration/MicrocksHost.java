package io.github.qa.foundry.app.integration;

import com.github.dockerjava.api.model.ExposedPort;
import com.github.dockerjava.api.model.PortBinding;
import com.github.dockerjava.api.model.Ports;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.microcks.testcontainers.MicrocksContainer;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.io.IOException;
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.net.ServerSocket;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.Map;
import org.testcontainers.containers.GenericContainer;
import org.testcontainers.containers.Network;
import org.testcontainers.containers.wait.strategy.Wait;
import org.testcontainers.utility.DockerImageName;
import org.testcontainers.utility.MountableFile;

/**
 * The host of the integration (E5.6, PRD H12): a real Microcks (JVM uber image)
 * whose UI logs its users in with a real Keycloak, realm {@code microcks}
 * ({@code keycloak/microcks-host-realm.json}): the public client
 * {@code microcks-app-js} of Microcks' UI, whose tokens carry the
 * {@code groups} claim, and Claire (password {@code claire}), member of
 * {@code payments-team}, a manager in Microcks who has imported Order API 1.3;
 * Foundry reads Microcks with its read-only service account
 * {@code foundry-reader}. Only {@code microcks-app-js} names Foundry
 * ({@code microcks-foundry}) in the audience of its tokens.
 * <p>
 * Keycloak listens and is published on the same free port, under the name
 * {@code keycloak}: the browser reaches it through a host-resolver rule
 * ({@link HostBrowserAdapter}), Microcks through the container network, so the
 * issuer of every token is the one Microcks and Foundry expect. Foundry, on the
 * test machine, takes the realm's keys from {@code localhost} and trusts that
 * issuer, and answers the cross-origin calls of Microcks' origin.
 */
public final class MicrocksHost implements QuarkusTestResourceLifecycleManager {
   static final String CLAIRE = "claire";
   private static final int KEYCLOAK_PORT = freePort();
   private static final String KEYCLOAK = "http://keycloak:" + KEYCLOAK_PORT;
   private static final String IMPORTED_API = "reference/order-api-1.3-microcks/order-api-1.3.yaml";
   private static final ObjectMapper JSON = new ObjectMapper();
   private static final HttpClient HTTP = HttpClient.newHttpClient();
   private static final Network NETWORK = Network.newNetwork();
   private static final GenericContainer<?> KEYCLOAK_CONTAINER = new GenericContainer<>(
         DockerImageName.parse("keycloak/keycloak:26.2.5")).withNetwork(NETWORK).withNetworkAliases("keycloak")
         .withEnv("KC_BOOTSTRAP_ADMIN_USERNAME", "admin").withEnv("KC_BOOTSTRAP_ADMIN_PASSWORD", "admin")
         .withEnv("KC_HOSTNAME", KEYCLOAK)
         .withCopyFileToContainer(MountableFile.forClasspathResource("keycloak/microcks-host-realm.json"),
               "/opt/keycloak/data/import/microcks-realm.json")
         .withCommand("start-dev", "--import-realm", "--http-port=" + KEYCLOAK_PORT).withExposedPorts(KEYCLOAK_PORT)
         .withCreateContainerCmdModifier(command -> command.getHostConfig().withPortBindings(
               new PortBinding(Ports.Binding.bindPort(KEYCLOAK_PORT), new ExposedPort(KEYCLOAK_PORT))))
         .waitingFor(Wait.forHttp("/realms/microcks").forStatusCode(200).withStartupTimeout(Duration.ofMinutes(3)));
   private static final MicrocksContainer MICROCKS = new MicrocksContainer(DockerImageName
         .parse("microcks/microcks-uber:1.16.0").asCompatibleSubstituteFor("quay.io/microcks/microcks-uber"))
         .withNetwork(NETWORK).withEnv("KEYCLOAK_ENABLED", "true").withEnv("KEYCLOAK_URL", KEYCLOAK)
         .withEnv("KEYCLOAK_PUBLIC_URL", KEYCLOAK);

   @Override
   public Map<String, String> start() {
      startContainers();
      String realm = "/realms/microcks";
      return Map.ofEntries(Map.entry("quarkus.oidc.tenant-enabled", "true"),
            Map.entry("quarkus.oidc.auth-server-url", "http://localhost:" + KEYCLOAK_PORT + realm),
            Map.entry("quarkus.oidc.discovery-enabled", "false"),
            Map.entry("quarkus.oidc.jwks-path", "protocol/openid-connect/certs"),
            Map.entry("quarkus.oidc.authorization-path", "protocol/openid-connect/auth"),
            Map.entry("quarkus.oidc.token-path", "protocol/openid-connect/token"),
            Map.entry("quarkus.oidc.token.issuer", KEYCLOAK + realm),
            Map.entry("quarkus.http.cors.origins", microcks()), Map.entry("foundry.microcks.url", microcks()),
            Map.entry("foundry.microcks.token-url", tokenEndpoint().toString()),
            Map.entry("foundry.microcks.client-secret-path", readerSecret().toString()));
   }

   /**
    * A token of Claire's, as the client {@code client} of the realm signs her in
    * (password grant): {@code microcks-app-js} names Foundry in its audience,
    * {@code another-app} does not.
    */
   static String claireToken(String client) {
      startContainers();
      return json(HttpRequest.newBuilder(tokenEndpoint()).header("Content-Type", "application/x-www-form-urlencoded")
            .POST(HttpRequest.BodyPublishers
                  .ofString("grant_type=password&client_id=" + client + "&username=" + CLAIRE + "&password=" + CLAIRE))
            .build()).path("access_token").asText();
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Testcontainers removes them at exit.
   }

   /** Microcks' UI, as the browser opens it. */
   static String microcks() {
      startContainers();
      return MICROCKS.getHttpEndpoint();
   }

   /**
    * The host-resolver rule that sends the browser's {@code keycloak} to Keycloak.
    */
   static String keycloakRule() {
      return "MAP keycloak 127.0.0.1";
   }

   private static synchronized void startContainers() {
      if (!KEYCLOAK_CONTAINER.isRunning()) {
         KEYCLOAK_CONTAINER.start();
      }
      if (!MICROCKS.isRunning()) {
         MICROCKS.start();
         importInMicrocks(IMPORTED_API);
      }
   }

   private static URI tokenEndpoint() {
      return URI.create("http://localhost:" + KEYCLOAK_PORT + "/realms/microcks/protocol/openid-connect/token");
   }

   /** The secret of Foundry's read-only service account, as a mounted file. */
   private static Path readerSecret() {
      try {
         Path secret = Files.createTempFile("foundry-reader", ".secret");
         Files.writeString(secret, "foundry-reader-secret");
         return secret;
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }

   /** Claire, a manager in Microcks, imports one API as she would in its UI. */
   private static void importInMicrocks(String resource) {
      String boundary = "foundry-" + System.nanoTime();
      String body = "--" + boundary + "\r\nContent-Disposition: form-data; name=\"file\"; filename=\"api.yaml\"\r\n"
            + "Content-Type: application/x-yaml\r\n\r\n" + read(resource) + "\r\n--" + boundary + "--\r\n";
      HttpRequest upload = HttpRequest.newBuilder(URI.create(MICROCKS.getHttpEndpoint() + "/api/artifact/upload"))
            .header("Authorization", "Bearer " + claireToken("microcks-app-js"))
            .header("Content-Type", "multipart/form-data; boundary=" + boundary)
            .POST(HttpRequest.BodyPublishers.ofString(body)).build();
      int status = send(upload).statusCode();
      if (status != 201) {
         throw new IllegalStateException("Microcks refused the import of " + resource + ": " + status);
      }
   }

   private static String read(String resource) {
      try (InputStream in = MicrocksHost.class.getClassLoader().getResourceAsStream(resource)) {
         return new String(in.readAllBytes(), StandardCharsets.UTF_8);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }

   private static JsonNode json(HttpRequest request) {
      try {
         return JSON.readTree(send(request).body());
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }

   private static HttpResponse<String> send(HttpRequest request) {
      try {
         return HTTP.send(request, HttpResponse.BodyHandlers.ofString());
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      } catch (InterruptedException e) {
         Thread.currentThread().interrupt();
         throw new IllegalStateException(e);
      }
   }

   private static int freePort() {
      try (ServerSocket socket = new ServerSocket(0)) {
         return socket.getLocalPort();
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }
}
