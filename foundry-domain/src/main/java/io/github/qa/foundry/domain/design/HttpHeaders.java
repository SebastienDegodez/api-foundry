package io.github.qa.foundry.domain.design;

import java.util.Locale;
import java.util.Set;

/**
 * The response headers HTTP itself sends, which a contract does not declare and
 * a divergence never reports (E2.9): {@code content-type}, {@code date},
 * {@code server}, {@code cache-control}, {@code access-control-*}…
 */
final class HttpHeaders {
   private static final String CORS = "access-control-";
   private static final Set<String> STANDARD = Set.of("content-type", "content-length", "content-encoding",
         "content-language", "content-location", "content-range", "content-disposition", "date", "server", "connection",
         "keep-alive", "transfer-encoding", "trailer", "upgrade", "vary", "cache-control", "pragma", "etag",
         "last-modified", "expires", "age", "location", "via", "alt-svc", "accept-ranges", "allow", "retry-after",
         "set-cookie", "strict-transport-security", "x-content-type-options", "x-frame-options", "x-xss-protection",
         "referrer-policy", "content-security-policy", "permissions-policy", "www-authenticate", "proxy-authenticate",
         "timing-allow-origin", "report-to", "nel", "server-timing");

   private HttpHeaders() {
   }

   static boolean standard(String name) {
      String lowered = name.toLowerCase(Locale.ROOT);
      return STANDARD.contains(lowered) || lowered.startsWith(CORS);
   }
}
