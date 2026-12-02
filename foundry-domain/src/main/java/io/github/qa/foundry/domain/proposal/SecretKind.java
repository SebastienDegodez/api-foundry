package io.github.qa.foundry.domain.proposal;

import java.util.regex.Pattern;

/**
 * The kinds of secret no delivered file may hold (E1.10): a private key, a
 * GitHub, an AWS or a Slack token.
 */
enum SecretKind {
   PRIVATE_KEY("private-key", "-----BEGIN [A-Z ]*PRIVATE KEY-----"), GITHUB_TOKEN("github-token",
         "\\bgh[pousr]_[A-Za-z0-9]{36,}"), AWS_ACCESS_KEY("aws-access-key",
               "\\b(AKIA|ASIA)[0-9A-Z]{16}\\b"), SLACK_TOKEN("slack-token", "\\bxox[abposr]-[A-Za-z0-9-]{10,}");

   private final String code;
   private final Pattern pattern;

   SecretKind(String code, String pattern) {
      this.code = code;
      this.pattern = Pattern.compile(pattern);
   }

   boolean isIn(ProposedFile file) {
      return pattern.matcher(file.content()).find();
   }

   CheckFinding foundIn(ProposedFile file) {
      return new CheckFinding(FindingReason.SECRET_FOUND, file.path(), code);
   }
}
