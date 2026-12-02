package io.github.qa.foundry.app.github;

import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.security.KeyPairGenerator;
import java.security.NoSuchAlgorithmException;
import java.util.Arrays;
import java.util.Base64;

/**
 * GitHub App private keys made for the tests, never committed: an RSA key is
 * generated once per test JVM and written to temporary files, in the PKCS#1
 * form GitHub hands out ({@code BEGIN RSA PRIVATE KEY}) and in PKCS#8
 * ({@code BEGIN PRIVATE KEY}).
 */
public final class GitHubAppKeys {
   /** Length of the PKCS#8 header before the PKCS#1 key of a 2048-bit RSA key. */
   private static final int PKCS8_HEADER = 26;
   private static byte[] pkcs8;

   private GitHubAppKeys() {
   }

   /** A key file as GitHub hands it out. */
   public static Path pkcs1File() {
      return write("RSA PRIVATE KEY", Arrays.copyOfRange(pkcs8(), PKCS8_HEADER, pkcs8().length));
   }

   public static Path pkcs8File() {
      return write("PRIVATE KEY", pkcs8());
   }

   private static synchronized byte[] pkcs8() {
      if (pkcs8 == null) {
         try {
            KeyPairGenerator generator = KeyPairGenerator.getInstance("RSA");
            generator.initialize(2048);
            pkcs8 = generator.generateKeyPair().getPrivate().getEncoded();
         } catch (NoSuchAlgorithmException e) {
            throw new IllegalStateException(e);
         }
      }
      return pkcs8;
   }

   private static Path write(String type, byte[] key) {
      String pem = "-----BEGIN " + type + "-----\n"
            + Base64.getMimeEncoder(64, "\n".getBytes(StandardCharsets.US_ASCII)).encodeToString(key) + "\n-----END "
            + type + "-----\n";
      try {
         Path file = Files.createTempFile("github-app-", ".pem");
         file.toFile().deleteOnExit();
         return Files.writeString(file, pem, StandardCharsets.US_ASCII);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }
}
