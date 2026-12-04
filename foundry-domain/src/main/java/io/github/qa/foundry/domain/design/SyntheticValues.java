package io.github.qa.foundry.domain.design;

import java.util.regex.Pattern;

/**
 * Whether an observed value is synthetic (E4.7): one the generators of PRD §9
 * and the documentation ranges reserve for examples, so it never enriches a
 * dictionary. An e-mail address or a URI whose host is {@code example.com},
 * {@code example.org}, {@code example.net} or below them, or under the
 * top-level domains {@code example}, {@code test}, {@code invalid},
 * {@code localhost}; an IPv4 address of {@code 192.0.2.0/24},
 * {@code 198.51.100.0/24} or {@code 203.0.113.0/24}, alone or as the host of a
 * URI. Only Foundry's own fixed expressions read the value.
 */
final class SyntheticValues {
   private static final String ADDRESS = "(?:192\\.0\\.2|198\\.51\\.100|203\\.0\\.113)\\.\\d{1,3}";
   private static final String HOST = "(?:" + ADDRESS
         + "|(?:[a-z0-9-]+\\.)*(?:example\\.(?:com|org|net)|example|test|invalid|localhost))";
   private static final Pattern SYNTHETIC = Pattern.compile(
         ADDRESS + "|[^@\\s]+@" + HOST + "|[a-z][a-z0-9+.-]*://(?:[^@/\\s]*@)?" + HOST + "(?::\\d+)?(?:[/?#].*)?",
         Pattern.CASE_INSENSITIVE);

   private SyntheticValues() {
   }

   static boolean holds(String value) {
      return SYNTHETIC.matcher(value).matches();
   }
}
