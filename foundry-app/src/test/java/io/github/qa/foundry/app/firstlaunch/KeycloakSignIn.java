package io.github.qa.foundry.app.firstlaunch;

import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.time.Duration;
import java.util.Map;
import org.testcontainers.containers.GenericContainer;
import org.testcontainers.containers.wait.strategy.Wait;
import org.testcontainers.utility.DockerImageName;
import org.testcontainers.utility.MountableFile;

/**
 * A real OIDC provider in a container (PRD H12, §11 Tests): Keycloak with the
 * realm {@code foundry} ({@code keycloak/foundry-realm.json}), whose user
 * {@code nadia} belongs to the group {@code payments-team} and whose client
 * {@code microcks-foundry} puts the groups in the claim {@code groups}. Foundry
 * signs its users in with it (authorization-code flow); the browser and Foundry
 * both reach it on the test machine, so the issuer is the same for both.
 * Started once per test JVM.
 */
public final class KeycloakSignIn implements QuarkusTestResourceLifecycleManager {
   static final String USER = "nadia";
   static final String PASSWORD = "nadia-password";
   private static final GenericContainer<?> KEYCLOAK = new GenericContainer<>(
         DockerImageName.parse("keycloak/keycloak:26.2.5")).withEnv("KC_BOOTSTRAP_ADMIN_USERNAME", "admin")
         .withEnv("KC_BOOTSTRAP_ADMIN_PASSWORD", "admin")
         .withCopyFileToContainer(MountableFile.forClasspathResource("keycloak/foundry-realm.json"),
               "/opt/keycloak/data/import/foundry-realm.json")
         .withCommand("start-dev", "--import-realm").withExposedPorts(8080)
         .waitingFor(Wait.forHttp("/realms/foundry").forStatusCode(200).withStartupTimeout(Duration.ofMinutes(3)));

   @Override
   public Map<String, String> start() {
      return Map.of("quarkus.oidc.tenant-enabled", "true", "quarkus.oidc.auth-server-url", realm(),
            "quarkus.oidc.client-id", "microcks-foundry", "quarkus.oidc.credentials.secret", "foundry-test-secret");
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Testcontainers removes it at exit.
   }

   /** The realm's address, as the browser and Foundry both reach it. */
   static synchronized String realm() {
      if (!KEYCLOAK.isRunning()) {
         KEYCLOAK.start();
      }
      return "http://localhost:" + KEYCLOAK.getMappedPort(8080) + "/realms/foundry";
   }
}
