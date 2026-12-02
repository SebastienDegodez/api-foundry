package io.github.qa.foundry.infrastructure.github;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.fasterxml.jackson.databind.JsonNode;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.security.GeneralSecurityException;
import java.security.KeyPair;
import java.security.KeyPairGenerator;
import java.security.Signature;
import java.time.Instant;
import java.util.Arrays;
import java.util.Base64;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The GitHub App's identity (E1.1, E1.5): its private key read from a mounted
 * file, in PKCS#1 as GitHub hands it out or in PKCS#8, and the token it signs
 * to authenticate as the App. The key never shows.
 */
class GitHubAppKeyTest {
   private static final Instant NOW = Instant.parse("2026-12-02T10:00:00Z");
   /** Length of the PKCS#8 header before the PKCS#1 key of a 2048-bit RSA key. */
   private static final int PKCS8_HEADER = 26;
   private static KeyPair pair;

   @TempDir
   static Path folder;

   @BeforeAll
   static void generate() throws GeneralSecurityException {
      KeyPairGenerator generator = KeyPairGenerator.getInstance("RSA");
      generator.initialize(2048);
      pair = generator.generateKeyPair();
   }

   @Test
   void signsATokenOfTheAppValidForNineMinutes() throws Exception {
      String[] token = GitHubAppKey.fromFile(" 123456 ", pkcs1()).token(NOW).split("\\.");

      JsonNode header = decoded(token[0]);
      JsonNode claims = decoded(token[1]);
      assertEquals("RS256", header.path("alg").asText());
      assertEquals("123456", claims.path("iss").asText());
      assertEquals(NOW.getEpochSecond() - 60, claims.path("iat").asLong());
      assertEquals(NOW.getEpochSecond() + 480, claims.path("exp").asLong());
      Signature rs256 = Signature.getInstance("SHA256withRSA");
      rs256.initVerify(pair.getPublic());
      rs256.update((token[0] + "." + token[1]).getBytes(StandardCharsets.US_ASCII));
      assertTrue(rs256.verify(Base64.getUrlDecoder().decode(token[2])), "signed with the App's key");
   }

   @Test
   void readsTheSameKeyInPkcs1AndInPkcs8() throws IOException {
      assertEquals(GitHubAppKey.fromFile("123456", pkcs1()).token(NOW),
            GitHubAppKey.fromFile("123456", pkcs8()).token(NOW));
   }

   @Test
   void refusesAFileWithoutAnRsaKeyNamingThePathOnly() throws IOException {
      String secret = "-----BEGIN RSA PRIVATE KEY-----\nc2VjcmV0\n-----END RSA PRIVATE KEY-----\n";
      Path file = Files.writeString(folder.resolve("broken.pem"), secret);
      Path text = Files.writeString(folder.resolve("text.pem"), "a-secret-that-is-no-key");

      IllegalArgumentException broken = assertThrows(IllegalArgumentException.class,
            () -> GitHubAppKey.fromFile("123456", file));
      IllegalArgumentException plain = assertThrows(IllegalArgumentException.class,
            () -> GitHubAppKey.fromFile("123456", text));

      assertTrue(broken.getMessage().contains(file.toString()), broken.getMessage());
      assertFalse(broken.getMessage().contains("c2VjcmV0"), broken.getMessage());
      assertFalse(plain.getMessage().contains("a-secret-that-is-no-key"), plain.getMessage());
   }

   @Test
   void refusesAnAppIdThatIsNotANumber() throws IOException {
      Path key = pkcs1();

      assertThrows(IllegalArgumentException.class, () -> GitHubAppKey.fromFile("my-app", key));
      assertThrows(IllegalArgumentException.class, () -> GitHubAppKey.fromFile(null, key));
   }

   @Test
   void tellsAFileItCannotReadByItsPath() {
      Path absent = folder.resolve("absent.pem");

      UncheckedIOException refusal = assertThrows(UncheckedIOException.class,
            () -> GitHubAppKey.fromFile("123456", absent));

      assertTrue(refusal.getMessage().contains(absent.toString()), refusal.getMessage());
   }

   @Test
   void neverShowsTheKey() throws IOException {
      assertEquals("GitHubAppKey[appId=123456, key=****]", GitHubAppKey.fromFile("123456", pkcs1()).toString());
   }

   @Test
   void neverShowsAnInstallationToken() {
      InstallationToken token = new InstallationToken("ghs_secret");
      Installation installation = new Installation(1001,
            GitHubApi.JSON.createObjectNode().put("contents", "read").put("pull_requests", "write"));

      assertFalse(token.toString().contains("ghs_secret"), token.toString());
      assertEquals("contents:write",
            installation.missingWrite(java.util.List.of("contents", "pull_requests")).orElseThrow());
      assertEquals(java.util.Optional.empty(), installation.missingWrite(java.util.List.of("pull_requests")));
   }

   @Test
   void sendsTheAppsTokensOverHttpsOnlyOrToTheLoopback() {
      IllegalArgumentException refusal = assertThrows(IllegalArgumentException.class,
            () -> new GitHubApi(java.net.URI.create("http://github.example.com/api/v3"),
                  java.time.Duration.ofSeconds(1)));

      assertTrue(refusal.getMessage().contains("https"), refusal.getMessage());
   }

   private static JsonNode decoded(String part) throws IOException {
      return GitHubApi.JSON.readTree(Base64.getUrlDecoder().decode(part));
   }

   private static Path pkcs1() throws IOException {
      byte[] pkcs8 = pair.getPrivate().getEncoded();
      return pem("pkcs1.pem", "RSA PRIVATE KEY", Arrays.copyOfRange(pkcs8, PKCS8_HEADER, pkcs8.length));
   }

   private static Path pkcs8() throws IOException {
      return pem("pkcs8.pem", "PRIVATE KEY", pair.getPrivate().getEncoded());
   }

   private static Path pem(String name, String type, byte[] key) throws IOException {
      return Files.writeString(folder.resolve(name),
            "-----BEGIN " + type + "-----\n"
                  + Base64.getMimeEncoder(64, "\n".getBytes(StandardCharsets.US_ASCII)).encodeToString(key)
                  + "\n-----END " + type + "-----\n",
            StandardCharsets.US_ASCII);
   }
}
