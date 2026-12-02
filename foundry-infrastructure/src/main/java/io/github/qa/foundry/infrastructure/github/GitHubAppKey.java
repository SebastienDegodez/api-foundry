package io.github.qa.foundry.infrastructure.github;

import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.security.GeneralSecurityException;
import java.security.KeyFactory;
import java.security.PrivateKey;
import java.security.Signature;
import java.security.spec.PKCS8EncodedKeySpec;
import java.time.Instant;
import java.util.Base64;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * The identity Foundry acts as on GitHub: a GitHub App, its App ID and its RSA
 * private key, read from a file mounted from an existing Kubernetes Secret (PRD
 * §11 Déploiement). The key is read once, when Foundry starts; a file that
 * holds no RSA private key in PEM (PKCS#1, as GitHub hands it out, or PKCS#8)
 * stops the start with a message naming the path only. The key never appears in
 * {@link #toString()} nor in any message.
 */
public final class GitHubAppKey {
   private static final Pattern PEM = Pattern
         .compile("-----BEGIN (RSA )?PRIVATE KEY-----([A-Za-z0-9+/=\\s]+)-----END \\1?PRIVATE KEY-----");
   /** {@code SEQUENCE { OID rsaEncryption, NULL }} of a PKCS#8 key. */
   private static final byte[] RSA_ALGORITHM = {0x30, 0x0d, 0x06, 0x09, 0x2a, (byte) 0x86, 0x48, (byte) 0x86,
         (byte) 0xf7, 0x0d, 0x01, 0x01, 0x01, 0x05, 0x00};
   private static final byte[] VERSION_ZERO = {0x02, 0x01, 0x00};
   /** GitHub accepts an App token for at most ten minutes. */
   private static final long LIFETIME_SECONDS = 540;
   /** Allows for a clock a little ahead of GitHub's. */
   private static final long CLOCK_DRIFT_SECONDS = 60;

   private final String appId;
   private final PrivateKey key;

   GitHubAppKey(String appId, PrivateKey key) {
      this.appId = appId;
      this.key = key;
   }

   /**
    * The App whose private key is the content of this file.
    *
    * @throws IllegalArgumentException
    *            when the App ID is blank or the file holds no RSA private key
    * @throws UncheckedIOException
    *            when the file cannot be read
    */
   public static GitHubAppKey fromFile(String appId, Path file) {
      if (appId == null || !appId.strip().matches("[0-9]+")) {
         throw new IllegalArgumentException("The GitHub App ID must be a number: foundry.github-app.id");
      }
      try {
         return new GitHubAppKey(appId.strip(), privateKey(Files.readString(file, StandardCharsets.US_ASCII), file));
      } catch (IOException e) {
         // The path only: never the content.
         throw new UncheckedIOException("Cannot read the GitHub App private key file " + file, e);
      }
   }

   /**
    * A JSON Web Token signed with the App's key (RS256), valid for nine minutes
    * from this instant: the App authenticates with it to find its installations.
    */
   String token(Instant now) {
      Base64.Encoder base64 = Base64.getUrlEncoder().withoutPadding();
      String header = base64.encodeToString("{\"alg\":\"RS256\",\"typ\":\"JWT\"}".getBytes(StandardCharsets.UTF_8));
      long issued = now.getEpochSecond() - CLOCK_DRIFT_SECONDS;
      String claims = base64.encodeToString(
            ("{\"iat\":" + issued + ",\"exp\":" + (issued + LIFETIME_SECONDS) + ",\"iss\":\"" + appId + "\"}")
                  .getBytes(StandardCharsets.UTF_8));
      String signed = header + "." + claims;
      return signed + "." + base64.encodeToString(signature(signed));
   }

   /** Never the key. */
   @Override
   public String toString() {
      return "GitHubAppKey[appId=" + appId + ", key=****]";
   }

   private byte[] signature(String content) {
      try {
         Signature rs256 = Signature.getInstance("SHA256withRSA");
         rs256.initSign(key);
         rs256.update(content.getBytes(StandardCharsets.US_ASCII));
         return rs256.sign();
      } catch (GeneralSecurityException e) {
         throw new IllegalStateException("Cannot sign the GitHub App token", e);
      }
   }

   private static PrivateKey privateKey(String pem, Path file) {
      Matcher matcher = PEM.matcher(pem);
      if (!matcher.find()) {
         throw new IllegalArgumentException("The GitHub App private key file " + file + " holds no RSA private key");
      }
      try {
         byte[] der = Base64.getMimeDecoder().decode(matcher.group(2));
         byte[] pkcs8 = matcher.group(1) == null ? der : pkcs8(der);
         return KeyFactory.getInstance("RSA").generatePrivate(new PKCS8EncodedKeySpec(pkcs8));
      } catch (GeneralSecurityException | IllegalArgumentException e) {
         // The path only: never the content, nor a parser's message about it.
         throw new IllegalArgumentException("The GitHub App private key file " + file + " holds no RSA private key");
      }
   }

   /** Wraps a PKCS#1 RSA key, as GitHub hands it out, into PKCS#8. */
   private static byte[] pkcs8(byte[] pkcs1) {
      ByteArrayOutputStream content = new ByteArrayOutputStream();
      content.writeBytes(VERSION_ZERO);
      content.writeBytes(RSA_ALGORITHM);
      content.writeBytes(element(0x04, pkcs1));
      return element(0x30, content.toByteArray());
   }

   /** A DER element: its tag, its length, its content. */
   private static byte[] element(int tag, byte[] content) {
      ByteArrayOutputStream element = new ByteArrayOutputStream();
      element.write(tag);
      element.writeBytes(length(content.length));
      element.writeBytes(content);
      return element.toByteArray();
   }

   private static byte[] length(int length) {
      if (length < 0x80) {
         return new byte[]{(byte) length};
      }
      if (length < 0x100) {
         return new byte[]{(byte) 0x81, (byte) length};
      }
      if (length < 0x10000) {
         return new byte[]{(byte) 0x82, (byte) (length >> 8), (byte) length};
      }
      return new byte[]{(byte) 0x83, (byte) (length >> 16), (byte) (length >> 8), (byte) length};
   }
}
