package io.github.qa.foundry.domain.proposal;

import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * The kinds of secret no delivered file nor pull request text may hold (E1.10):
 * keys and tokens recognised by their shape, and the values of a password or of
 * an {@code Authorization} header unless they are placeholders
 * ({@code <token>}, {@code ${PASSWORD}}, {@code {{token}}}, {@code ****}).
 */
enum SecretKind {
   PRIVATE_KEY("private-key", "(?<value>-----BEGIN [A-Z ]*PRIVATE KEY-----)"), GITHUB_TOKEN("github-token",
         "\\b(?<value>gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{22,})"), AWS_ACCESS_KEY("aws-access-key",
               "\\b(?<value>(?:AKIA|ASIA)[0-9A-Z]{16})\\b"), SLACK_TOKEN("slack-token",
                     "\\b(?<value>xox[abposr]-[A-Za-z0-9-]{10,})"), STRIPE_KEY("stripe-key",
                           "\\b(?<value>[rs]k_live_[0-9A-Za-z]{16,})"), GOOGLE_API_KEY("google-api-key",
                                 "\\b(?<value>AIza[0-9A-Za-z_-]{35})"), JSON_WEB_TOKEN("json-web-token",
                                       "\\b(?<value>eyJ[A-Za-z0-9_-]{8,}\\.eyJ[A-Za-z0-9_-]{8,}\\.[A-Za-z0-9_-]{8,})"), AUTHORIZATION(
                                             "authorization",
                                             "(?i)\\bauthorization[\"']?\\s*[:=]\\s*[\"']?(?:(?:bearer|basic|token|digest)\\s+)?(?<value>[^\\s\"',]+)"), PASSWORD(
                                                   "password",
                                                   "(?i)\\b(?:password|passwd|pwd)[\"']?\\s*[:=]\\s*[\"']?(?<value>[^\\s\"',]+)");

   private static final Pattern PLACEHOLDER = Pattern.compile(
         "(?i)<[^>]*>|\\$\\{[^}]*}|\\{\\{[^}]*}}|\\*+|x{3,}|\\.{3}|changeme|change-me|placeholder|redacted|example");

   private final String code;
   private final Pattern pattern;

   SecretKind(String code, String pattern) {
      this.code = code;
      this.pattern = Pattern.compile(pattern);
   }

   /** Whether the text holds a value of this kind that is not a placeholder. */
   boolean isIn(ScannedText text) {
      Matcher matcher = pattern.matcher(text.text().value());
      return matcher.results().map(match -> match.group("value"))
            .anyMatch(value -> !PLACEHOLDER.matcher(value).matches());
   }

   CheckFinding foundIn(ScannedText text) {
      return new CheckFinding(FindingReason.SECRET_FOUND, text.path().value(), code);
   }
}
