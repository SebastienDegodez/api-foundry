package io.github.qa.foundry.infrastructure.github;

import com.fasterxml.jackson.databind.JsonNode;
import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import java.util.List;
import java.util.stream.StreamSupport;
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;
import java.util.Base64;
import java.util.Optional;

/**
 * Reads a contract file on a branch of a GitHub repository, as the GitHub App,
 * with a token that may only read contents (E1.1): the Anti-Corruption Layer
 * that turns GitHub's file content
 * ({@code GET /repos/{owner}/{repo}/contents/{path}?ref={branch}}, base64) into
 * a source-neutral {@link ContractDocument} named by its path. A repository of
 * another forge, a repository the App is not installed on, or a branch without
 * that file, gives none. GitHub not answering in time, or answering an error,
 * is {@link RepositoryUnavailable}.
 */
final class GitHubContracts implements RepositoryContracts, RepositoryContractFiles {
   private final GitHubApp app;

   GitHubContracts(GitHubApp app) {
      this.app = app;
   }

   @Override
   public Optional<ContractDocument> contractAt(ContractLocation location) {
      try {
         return Optional.of(location).filter(GitHubContracts::onGitHub)
               .flatMap(onGitHub -> app.installationOn(onGitHub.branch().repository()))
               .flatMap(installation -> read(location,
                     app.tokenFor(installation, location.branch().repository(), GitHubApp.READ_CONTENTS)));
      } catch (GitHubUnreachable unreachable) {
         throw new RepositoryUnavailable(Forge.GITHUB, unreachable);
      }
   }

   /**
    * The files of the branch, as the App reads them with a token that may only
    * read contents: the paths of the {@code blob} entries of
    * {@code GET /repos/{owner}/{repo}/git/trees/{branch}?recursive=1} (E5.6).
    */
   @Override
   public List<String> filesOn(RepositoryBranch branch) {
      try {
         return Optional.of(branch).filter(onGitHub -> onGitHub.repository().forge() == Forge.GITHUB)
               .flatMap(onGitHub -> app.installationOn(onGitHub.repository())).map(installation -> tree(branch,
                     app.tokenFor(installation, branch.repository(), GitHubApp.READ_CONTENTS)))
               .orElse(List.of());
      } catch (GitHubUnreachable unreachable) {
         throw new RepositoryUnavailable(Forge.GITHUB, unreachable);
      }
   }

   private List<String> tree(RepositoryBranch branch, InstallationToken token) {
      GitHubAnswer tree = app.api().get("/repos/" + branch.repository().value() + "/git/trees/"
            + URLEncoder.encode(branch.branch().value(), StandardCharsets.UTF_8) + "?recursive=1", token.value());
      if (tree.is(404)) {
         return List.of();
      }
      return StreamSupport.stream(GitHubApp.succeeded(tree).path("tree").spliterator(), false)
            .filter(entry -> "blob".equals(entry.path("type").asText())).map(entry -> entry.path("path").asText())
            .toList();
   }

   private Optional<ContractDocument> read(ContractLocation location, InstallationToken token) {
      GitHubAnswer file = app.api()
            .get("/repos/" + location.branch().repository().value() + "/contents/" + location.path().value() + "?ref="
                  + URLEncoder.encode(location.branch().branch().value(), StandardCharsets.UTF_8), token.value());
      if (file.is(404)) {
         return Optional.empty();
      }
      return Optional.of(GitHubApp.succeeded(file)).filter(GitHubContracts::isBase64File)
            .map(content -> new ContractDocument(location.path().value(), decoded(content)));
   }

   private static boolean onGitHub(ContractLocation location) {
      return location.branch().repository().forge() == Forge.GITHUB;
   }

   private static boolean isBase64File(JsonNode content) {
      return "file".equals(content.path("type").asText()) && "base64".equals(content.path("encoding").asText());
   }

   private static String decoded(JsonNode content) {
      return new String(Base64.getMimeDecoder().decode(content.path("content").asText()), StandardCharsets.UTF_8);
   }
}
