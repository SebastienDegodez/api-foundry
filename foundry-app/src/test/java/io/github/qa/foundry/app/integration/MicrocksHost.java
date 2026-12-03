package io.github.qa.foundry.app.integration;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedKeycloak;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.io.IOException;
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Map;

/**
 * The host of the integration (E5.6, PRD H12): a real Microcks (JVM uber image)
 * whose UI logs its users in with a real Keycloak, realm {@code microcks}
 * ({@code keycloak/microcks-realm.json}), both shared by the test JVM
 * ({@link SharedKeycloak}): the public client {@code microcks-app-js} of
 * Microcks' UI, whose tokens carry the {@code groups} claim, and Claire
 * (password {@code claire}), member of {@code payments-team}, a manager in
 * Microcks who has imported Order API 1.3; Foundry reads Microcks with its
 * read-only service account {@code foundry-reader}. Only
 * {@code microcks-app-js} names Foundry ({@code microcks-foundry}) in the
 * audience of its tokens.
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
   private static final String IMPORTED_API = "reference/order-api-1.3-microcks/order-api-1.3.yaml";
   private static final ObjectMapper JSON = new ObjectMapper();
   private static final HttpClient HTTP = HttpClient.newHttpClient();

   @Override
   public Map<String, String> start() {
      String realm = "/realms/microcks";
      return Map.ofEntries(Map.entry("quarkus.oidc.tenant-enabled", "true"),
            Map.entry("quarkus.oidc.auth-server-url", SharedKeycloak.localUrl() + realm),
            Map.entry("quarkus.oidc.discovery-enabled", "false"),
            Map.entry("quarkus.oidc.jwks-path", "protocol/openid-connect/certs"),
            Map.entry("quarkus.oidc.authorization-path", "protocol/openid-connect/auth"),
            Map.entry("quarkus.oidc.token-path", "protocol/openid-connect/token"),
            Map.entry("quarkus.oidc.token.issuer", SharedKeycloak.networkUrl() + realm),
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
      return json(HttpRequest.newBuilder(tokenEndpoint()).header("Content-Type", "application/x-www-form-urlencoded")
            .POST(HttpRequest.BodyPublishers
                  .ofString("grant_type=password&client_id=" + client + "&username=" + CLAIRE + "&password=" + CLAIRE))
            .build()).path("access_token").asText();
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Ryuk removes them at exit.
   }

   /** Microcks' UI, as the browser opens it. */
   static String microcks() {
      SharedMicrocks microcks = SharedKeycloak.protectedMicrocks();
      SharedContainers.once("microcks.protected.imported", () -> importInMicrocks(microcks, IMPORTED_API));
      return microcks.getHttpEndpoint();
   }

   /**
    * The host-resolver rule that sends the browser's {@code keycloak} to Keycloak.
    */
   static String keycloakRule() {
      return "MAP keycloak 127.0.0.1";
   }

   private static URI tokenEndpoint() {
      return URI.create(SharedKeycloak.localUrl() + "/realms/microcks/protocol/openid-connect/token");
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
   private static void importInMicrocks(SharedMicrocks microcks, String resource) {
      String boundary = "foundry-" + System.nanoTime();
      String body = "--" + boundary + "\r\nContent-Disposition: form-data; name=\"file\"; filename=\"api.yaml\"\r\n"
            + "Content-Type: application/x-yaml\r\n\r\n" + read(resource) + "\r\n--" + boundary + "--\r\n";
      HttpRequest upload = HttpRequest.newBuilder(URI.create(microcks.getHttpEndpoint() + "/api/artifact/upload"))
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

}
