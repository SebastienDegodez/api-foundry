package io.github.qa.foundry.domain.proposal;

import java.util.EnumSet;
import java.util.Set;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * The kinds of secret the checks look for (E1.10): keys and tokens recognised
 * by their shape, which fail anywhere; and credentials an example may show (a
 * password, an {@code Authorization} header, a long hex {@code client_secret}
 * or {@code x-api-key}), flagged in an examples file and failing in the pull
 * request text. A password or client secret is found at the end of a longer
 * name too ({@code user_pwd}, {@code newPassword},
 * {@code OAUTH_CLIENT_SECRET}). A placeholder ({@code <token>},
 * {@code ${PASSWORD}}, {@code {{token}}}, {@code ****}) is never a secret.
 */
enum SecretKind {
   // @formatter:off
   PRIVATE_KEY("private-key", "(?<value>-----BEGIN [A-Z ]*PRIVATE KEY-----)"),
   GITHUB_TOKEN("github-token", "\\b(?<value>gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{22,})"),
   AWS_ACCESS_KEY("aws-access-key", "\\b(?<value>(?:AKIA|ASIA)[0-9A-Z]{16})\\b"),
   SLACK_TOKEN("slack-token", "\\b(?<value>xox[abposr]-[A-Za-z0-9-]{10,})"),
   STRIPE_KEY("stripe-key", "\\b(?<value>[rs]k_live_[0-9A-Za-z]{16,})"),
   GOOGLE_API_KEY("google-api-key", "\\b(?<value>AIza[0-9A-Za-z_-]{35})"),
   JSON_WEB_TOKEN("json-web-token", "\\b(?<value>eyJ[A-Za-z0-9_-]{8,}\\.eyJ[A-Za-z0-9_-]{8,}\\.[A-Za-z0-9_-]{8,})"),
   AUTHORIZATION("authorization",
         "(?i)\\bauthorization[\"']?[ \\t]*[:=][ \\t]*[\"']?(?:(?:bearer|basic|token|digest)[ \\t]+)?(?<value>[^\\s\"',]+)"),
   PASSWORD("password", "(?i)(?:password|passwd|pwd)[\"']?[ \\t]*[:=][ \\t]*[\"']?(?!(?:true|false|null)(?![^\\s\"',]))(?<value>[^\\s\"',]+)"),
   CLIENT_SECRET("client-secret", "(?i)client[_-]?secret[\"']?[ \\t]*[:=][ \\t]*[\"']?(?<value>[0-9a-f]{32,})\\b"),
   API_KEY("api-key", "(?i)\\bx-api-key[\"']?[ \\t]*[:=][ \\t]*[\"']?(?<value>[0-9a-f]{32,})\\b");
   // @formatter:on

   /**
    * Credentials an example may legitimately show (a login API's password, an
    * Authorization header): only flagged in an examples file, for a person to look
    * at; they still fail in the pull request text.
    */
   private static final Set<SecretKind> LEGITIMATE_IN_EXAMPLES = EnumSet.of(AUTHORIZATION, PASSWORD, CLIENT_SECRET,
         API_KEY);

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

   /** A secret in the pull request text: it fails, whatever its kind. */
   CheckFinding foundIn(ScannedText text) {
      return new CheckFinding(FindingReason.SECRET_FOUND, text.path().value(), code);
   }

   /**
    * A secret in an examples file: a credential an example may show is flagged, a
    * key or token recognised by its shape fails.
    */
   CheckFinding foundInExample(ScannedText text) {
      if (LEGITIMATE_IN_EXAMPLES.contains(this)) {
         return new CheckFinding(FindingReason.SECRET_SUSPECTED, text.path().value(), code);
      }
      return foundIn(text);
   }
}
