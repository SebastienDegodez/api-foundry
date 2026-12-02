package io.github.qa.foundry.app.integration;

import com.github.dockerjava.api.model.ExposedPort;
import com.github.dockerjava.api.model.PortBinding;
import com.github.dockerjava.api.model.Ports;
import io.github.microcks.testcontainers.MicrocksContainer;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.ServerSocket;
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
 * {@code payments-team}.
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
      return Map.of("quarkus.oidc.tenant-enabled", "true", "quarkus.oidc.auth-server-url",
            "http://localhost:" + KEYCLOAK_PORT + realm, "quarkus.oidc.discovery-enabled", "false",
            "quarkus.oidc.jwks-path", "protocol/openid-connect/certs", "quarkus.oidc.authorization-path",
            "protocol/openid-connect/auth", "quarkus.oidc.token-path", "protocol/openid-connect/token",
            "quarkus.oidc.token.issuer", KEYCLOAK + realm, "quarkus.http.cors.origins", microcks());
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
