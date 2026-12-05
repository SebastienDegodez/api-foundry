package io.github.qa.foundry.app.proposal;

/**
 * Refusal of a correction pull request whose request names no digest of the
 * preview it opens (E1.9, E1.15, principle 1): a malformed request, never an
 * outdated preview.
 */
public final class PreviewDigestMissing extends RuntimeException {
   public PreviewDigestMissing() {
      super("PreviewDigestMissing");
   }

   /** The digest the request names, refused when it names none. */
   public static String required(String digest) {
      if (digest == null || digest.isBlank()) {
         throw new PreviewDigestMissing();
      }
      return digest;
   }
}
