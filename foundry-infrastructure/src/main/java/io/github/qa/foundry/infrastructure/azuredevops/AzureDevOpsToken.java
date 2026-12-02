package io.github.qa.foundry.infrastructure.azuredevops;

import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Arrays;
import java.util.Base64;
import java.util.Locale;
import java.util.Optional;
import java.util.function.UnaryOperator;

/**
 * The identity Foundry acts as on Azure DevOps: a token read from a file
 * mounted from an existing Kubernetes Secret (PRD §11 Déploiement), either a
 * personal access token, sent as {@code Basic} with an empty user name, or a
 * service principal's or managed identity's Microsoft Entra token, sent as
 * {@code Bearer}. The file is read again at each exchange, so a token rotated
 * in the Secret is taken without a restart. A file that cannot be read or holds
 * no token, or an unknown kind, stops the start with a message naming the path
 * or the kind only. The token never appears in {@link #toString()} nor in any
 * message.
 */
public final class AzureDevOpsToken {
   private final Path file;
   private final Kind kind;

   private AzureDevOpsToken(Path file, Kind kind) {
      this.file = file;
      this.kind = kind;
   }

   /**
    * The token held by this file, of this kind ({@code pat} or {@code bearer}).
    *
    * @throws IllegalArgumentException
    *            when the kind is unknown or the file cannot be read or holds no
    *            token
    */
   public static AzureDevOpsToken fromFile(Path file, String kind) {
      AzureDevOpsToken token = new AzureDevOpsToken(file, Kind.named(kind));
      token.value().orElseThrow(() -> new IllegalArgumentException(
            "The Azure DevOps token file cannot be read or holds no token: " + file));
      return token;
   }

   /**
    * The {@code Authorization} header of an exchange, from the file as it is now.
    *
    * @throws AzureDevOpsUnreachable
    *            when the file can no longer be read or holds no token
    */
   String authorization() {
      return value().map(kind.header)
            .orElseThrow(() -> new AzureDevOpsUnreachable("the Azure DevOps token file holds no token"));
   }

   private Optional<String> value() {
      try {
         return Optional.of(Files.readString(file, StandardCharsets.UTF_8).strip()).filter(text -> !text.isEmpty());
      } catch (IOException unreadable) {
         return Optional.empty();
      }
   }

   /** Never the token. */
   @Override
   public String toString() {
      return "AzureDevOpsToken[" + kind.name().toLowerCase(Locale.ROOT) + ", ****]";
   }

   /** How a token of each kind is presented to Azure DevOps. */
   private enum Kind {
      PAT(token -> "Basic "
            + Base64.getEncoder().encodeToString((":" + token).getBytes(StandardCharsets.UTF_8))), BEARER(
                  token -> "Bearer " + token);

      private final UnaryOperator<String> header;

      Kind(UnaryOperator<String> header) {
         this.header = header;
      }

      static Kind named(String text) {
         return Arrays.stream(values()).filter(kind -> kind.name().toLowerCase(Locale.ROOT).equals(text)).findFirst()
               .orElseThrow(() -> new IllegalArgumentException(
                     "foundry.azure-devops.token-kind must be pat or bearer: " + text));
      }
   }
}
