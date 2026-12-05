package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.regex.Pattern;

/**
 * The shapes of a secret, those the delivery checks look for (E1.10): keys and
 * tokens told by their shape, and credentials written as a key and its value,
 * on one line ({@code [ \t]*}, never across lines). A placeholder
 * ({@code <token>}, {@code ${PASSWORD}}, {@code {{token}}}, {@code ****}) is
 * none. Only a text of at most {@value NamedValue#LONGEST} characters is looked
 * at, by Foundry's own expressions, never by a pattern of a contract.
 */
final class SecretShapes {
   // @formatter:off
   private static final List<Pattern> SHAPES = List.of(
         Pattern.compile("(?<value>-----BEGIN [A-Z ]*PRIVATE KEY-----)"),
         Pattern.compile("\\b(?<value>gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{22,})"),
         Pattern.compile("\\b(?<value>(?:AKIA|ASIA)[0-9A-Z]{16})\\b"),
         Pattern.compile("\\b(?<value>xox[abposr]-[A-Za-z0-9-]{10,})"),
         Pattern.compile("\\b(?<value>[rs]k_live_[0-9A-Za-z]{16,})"),
         Pattern.compile("\\b(?<value>AIza[0-9A-Za-z_-]{35})"),
         Pattern.compile("\\b(?<value>eyJ[A-Za-z0-9_-]{8,}\\.eyJ[A-Za-z0-9_-]{8,}\\.[A-Za-z0-9_-]{8,})"),
         Pattern.compile("(?i)\\bauthorization[\"']?[ \\t]*[:=][ \\t]*[\"']?(?:(?:bearer|basic|token|digest)[ \\t]+)?(?<value>[^\\s\"',]+)"),
         Pattern.compile("(?i)(?:password|passwd|pwd)[\"']?[ \\t]*[:=][ \\t]*[\"']?(?!(?:true|false|null)(?![^\\s\"',]))(?<value>[^\\s\"',]+)"),
         Pattern.compile("(?i)client[_-]?secret[\"']?[ \\t]*[:=][ \\t]*[\"']?(?<value>[0-9a-f]{32,})\\b"),
         Pattern.compile("(?i)\\bx-api-key[\"']?[ \\t]*[:=][ \\t]*[\"']?(?<value>[0-9a-f]{32,})\\b"));
   // @formatter:on
   private static final Pattern PLACEHOLDER = Pattern.compile(
         "(?i)<[^>]*>|\\$\\{[^}]*}|\\{\\{[^}]*}}|\\*+|x{3,}|\\.{3}|changeme|change-me|placeholder|redacted|example");

   private SecretShapes() {
   }

   /** Whether the text holds a secret that is not a placeholder. */
   static boolean shown(String text) {
      return SHAPES.stream().anyMatch(shape -> shape.matcher(text).results().map(match -> match.group("value"))
            .anyMatch(value -> !PLACEHOLDER.matcher(value).matches()));
   }
}
