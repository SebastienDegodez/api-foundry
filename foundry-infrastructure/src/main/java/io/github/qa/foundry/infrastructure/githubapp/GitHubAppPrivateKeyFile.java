package io.github.qa.foundry.infrastructure.githubapp;

import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;

/**
 * The GitHub App private key file mounted from an existing Kubernetes Secret
 * (PRD §11 Déploiement). Only its presence is checked: its content is never
 * read here, so it can never be shown.
 */
public final class GitHubAppPrivateKeyFile {
   private final Path path;

   public GitHubAppPrivateKeyFile(Path path) {
      this.path = path;
   }

   /**
    * @return whether the file exists, can be read and is not empty
    */
   public boolean readable() {
      try {
         return Files.isRegularFile(path) && Files.isReadable(path) && Files.size(path) > 0;
      } catch (IOException unreadable) {
         return false;
      }
   }
}
