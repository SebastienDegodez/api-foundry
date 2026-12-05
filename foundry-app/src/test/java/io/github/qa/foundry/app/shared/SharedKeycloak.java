package io.github.qa.foundry.app.shared;

import com.github.dockerjava.api.model.ExposedPort;
import com.github.dockerjava.api.model.PortBinding;
import com.github.dockerjava.api.model.Ports;
import java.io.IOException;
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.net.ServerSocket;
import java.nio.charset.StandardCharsets;
import java.time.Duration;
import java.util.Map;
import org.testcontainers.containers.GenericContainer;
import org.testcontainers.containers.Network;
import org.testcontainers.containers.wait.strategy.Wait;
import org.testcontainers.images.builder.Transferable;
import org.testcontainers.utility.DockerImageName;

/**
 * The one Keycloak of the test JVM, and the one Microcks it protects, each
 * started once on first use ({@link SharedContainers}) and kept for the JVM.
 * Keycloak holds two realms:
 * <ul>
 * <li>{@code foundry} ({@code keycloak/foundry-realm.json}): Foundry signs its
 * users in with it; the browser and Foundry both reach it on {@code localhost},
 * so its issuer is {@code http://localhost:<port>};</li>
 * <li>{@code microcks} ({@code keycloak/microcks-realm.json}): the realm of the
 * protected Microcks, with Foundry's read-only service account
 * {@code foundry-reader} (tokens of 5 seconds, every token issued or refused
 * recorded) and Claire, a manager in Microcks, signed in by Microcks' UI client
 * {@code microcks-app-js}. Its front-end URL is {@code http://keycloak:<port>},
 * so every token has the issuer Microcks expects, wherever it was taken
 * from.</li>
 * </ul>
 * Keycloak listens and is published on the same free port, under the name
 * {@code keycloak} on the containers' network: Microcks reaches it there, a
 * browser through a host-resolver rule, the test machine on {@code localhost}.
 */
public final class SharedKeycloak {
   private static final DockerImageName IMAGE = DockerImageName.parse("keycloak/keycloak:26.2.5");

   private SharedKeycloak() {
   }

   /** The port Keycloak listens and is published on. */
   public static int port() {
      return Integer.parseInt(keycloak().get("port"));
   }

   /** Keycloak's base URL on the test machine. */
   public static String localUrl() {
      return "http://localhost:" + port();
   }

   /** Keycloak's base URL on the containers' network, as the browser maps it. */
   public static String networkUrl() {
      return "http://keycloak:" + port();
   }

   /**
    * The Microcks protected by realm {@code microcks} (JVM uber image, Keycloak
    * enabled), started once per test JVM.
    */
   public static SharedMicrocks protectedMicrocks() {
      Map<String, String> keycloak = keycloak();
      String url = "http://keycloak:" + keycloak.get("port");
      return SharedMicrocks.of("protected", () -> SharedMicrocks.jvm().withNetworkMode(keycloak.get("network"))
            .withEnv("KEYCLOAK_ENABLED", "true").withEnv("KEYCLOAK_URL", url).withEnv("KEYCLOAK_PUBLIC_URL", url));
   }

   private static Map<String, String> keycloak() {
      return SharedContainers.once("keycloak", () -> {
         int port = freePort();
         String url = "http://keycloak:" + port;
         Network network = Network.newNetwork();
         GenericContainer<?> keycloak = new GenericContainer<>(IMAGE).withNetwork(network)
               .withNetworkAliases("keycloak").withEnv("KC_BOOTSTRAP_ADMIN_USERNAME", "admin")
               .withEnv("KC_BOOTSTRAP_ADMIN_PASSWORD", "admin").withEnv("JAVA_OPTS_KC_HEAP", "-Xms64m -Xmx512m")
               .withCopyToContainer(Transferable.of(read("keycloak/foundry-realm.json")),
                     "/opt/keycloak/data/import/foundry-realm.json")
               .withCopyToContainer(
                     Transferable.of(read("keycloak/microcks-realm.json").replace("@KEYCLOAK_URL@", url)),
                     "/opt/keycloak/data/import/microcks-realm.json")
               .withCommand("start-dev", "--import-realm", "--http-port=" + port).withExposedPorts(port)
               .withCreateContainerCmdModifier(command -> command.getHostConfig()
                     .withPortBindings(new PortBinding(Ports.Binding.bindPort(port), new ExposedPort(port))))
               .waitingFor(
                     Wait.forHttp("/realms/microcks").forStatusCode(200).withStartupTimeout(Duration.ofMinutes(3)));
         keycloak.start();
         return Map.of("port", String.valueOf(port), "network", network.getId(), SharedContainers.CONTAINER,
               keycloak.getContainerId());
      });
   }

   private static String read(String resource) {
      try (InputStream in = SharedKeycloak.class.getClassLoader().getResourceAsStream(resource)) {
         return new String(in.readAllBytes(), StandardCharsets.UTF_8);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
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
