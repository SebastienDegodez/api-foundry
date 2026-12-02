package io.github.qa.foundry.domain.proposal;

import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.HexFormat;

/**
 * The Git identity of a file's content (E5.3): the SHA-1 of
 * {@code blob <length>\0<bytes>}, as Git, GitHub and Azure DevOps name a blob.
 */
public record BlobId(String value) {
   /** The identity Git gives this UTF-8 text. */
   public static BlobId of(String text) {
      byte[] content = text.getBytes(StandardCharsets.UTF_8);
      try {
         MessageDigest digest = MessageDigest.getInstance("SHA-1");
         digest.update(("blob " + content.length + "\0").getBytes(StandardCharsets.US_ASCII));
         return new BlobId(HexFormat.of().formatHex(digest.digest(content)));
      } catch (NoSuchAlgorithmException everyJavaPlatformHasIt) {
         throw new IllegalStateException(everyJavaPlatformHasIt);
      }
   }
}
