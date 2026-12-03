package io.github.qa.foundry.app.firstlaunch;

import static io.restassured.RestAssured.given;

import io.github.qa.foundry.app.shared.SharedKeycloak;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * A real OIDC provider in a container (PRD H12, §11 Tests): Keycloak with the
 * realm {@code foundry} ({@code keycloak/foundry-realm.json}), whose user
 * {@code nadia} belongs to the group {@code payments-team}, {@code karim} to
 * {@code claims-team}, and whose client {@code microcks-foundry} puts the
 * groups in the claim {@code groups}. Foundry signs its users in with it
 * (authorization-code flow); the browser and Foundry both reach it on the test
 * machine, so the issuer is the same for both. The one Keycloak of the test JVM
 * ({@link SharedKeycloak}), started on first use.
 */
public final class KeycloakSignIn implements QuarkusTestResourceLifecycleManager {
   static final String USER = "nadia";
   static final String PASSWORD = "nadia-password";
   static final String OTHER_USER = "karim";
   static final String OTHER_PASSWORD = "karim-password";

   @Override
   public Map<String, String> start() {
      return Map.of("quarkus.oidc.tenant-enabled", "true", "quarkus.oidc.auth-server-url", realm(),
            "quarkus.oidc.client-id", "microcks-foundry", "quarkus.oidc.credentials.secret", "foundry-test-secret");
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Ryuk removes it at exit.
   }

   /**
    * An access token of a user of the realm, as an API client gets one (the
    * password grant of the test client), for calls with a bearer token.
    */
   static String accessToken(String user, String password) {
      return given().formParam("grant_type", "password").formParam("client_id", "microcks-foundry")
            .formParam("client_secret", "foundry-test-secret").formParam("username", user)
            .formParam("password", password).formParam("scope", "openid")
            .post(realm() + "/protocol/openid-connect/token").then().statusCode(200).extract().path("access_token");
   }

   /** The realm's address, as the browser and Foundry both reach it. */
   static String realm() {
      return SharedKeycloak.localUrl() + "/realms/foundry";
   }
}
