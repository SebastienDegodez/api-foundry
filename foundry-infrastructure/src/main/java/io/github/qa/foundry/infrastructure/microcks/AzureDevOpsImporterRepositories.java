package io.github.qa.foundry.infrastructure.microcks;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.net.URI;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * The Azure DevOps repository a Microcks importer reads its artifact from, told
 * from the importer's repository URL (API ownership rule): a file of
 * {@code dev.azure.com}
 * ({@code /organization/project/_apis/git/repositories/name/items?path=...},
 * {@code /organization/project/_git/name?path=...}), of the legacy
 * {@code organization.visualstudio.com} ({@code /project/_git/name},
 * {@code /DefaultCollection/project/_git/name}, and its {@code _apis} form), or
 * of the Azure DevOps Server Foundry is set to
 * ({@code foundry.azure-devops.url}, {@code https://server/tfs}:
 * {@code /tfs/collection/project/_git/name}, the collection read as the
 * organization). Names are percent-decoded; a name that is not a git name (a
 * project with a space) names no repository. A repository given by its id, or
 * by the short form {@code /organization/_git/name}, names no repository
 * either: the API is common.
 */
final class AzureDevOpsImporterRepositories {
   private static final String DEV_AZURE = "dev.azure.com";
   private static final String VISUAL_STUDIO = ".visualstudio.com";
   private static final String DEFAULT_COLLECTION = "DefaultCollection";
   private static final String GIT = "_git";
   private static final List<String> API = List.of("_apis", "git", "repositories");

   private final URI server;

   AzureDevOpsImporterRepositories(URI server) {
      this.server = server;
   }

   /** The repository of this importer URL; empty for any other URL. */
   Optional<RepositoryName> of(URI url) {
      String host = ImporterRepositories.host(url);
      List<String> segments = ImporterRepositories.segments(String.valueOf(url.getPath()));
      if (host.equals(DEV_AZURE)) {
         return repository(segments);
      }
      if (host.endsWith(VISUAL_STUDIO)) {
         return repository(Stream.concat(Stream.of(host.substring(0, host.length() - VISUAL_STUDIO.length())),
               segments.stream().dropWhile(DEFAULT_COLLECTION::equalsIgnoreCase)).toList());
      }
      if (underServer(url)) {
         return repository(ImporterRepositories.segments(url.getPath().substring(serverPath().length())));
      }
      return Optional.empty();
   }

   private boolean underServer(URI url) {
      return ImporterRepositories.host(url).equals(ImporterRepositories.host(server))
            && ImporterRepositories.port(url) == ImporterRepositories.port(server)
            && String.valueOf(url.getPath()).startsWith(serverPath() + "/");
   }

   private String serverPath() {
      String path = String.valueOf(server.getPath());
      return path.endsWith("/") ? path.substring(0, path.length() - 1) : path;
   }

   /**
    * {@code organization/project/_git/name...} or
    * {@code organization/project/_apis/git/repositories/name...}.
    */
   private static Optional<RepositoryName> repository(List<String> segments) {
      if (segments.size() >= 4 && segments.get(2).equalsIgnoreCase(GIT)) {
         return Optional.of(named(segments, 3));
      }
      if (segments.size() >= 6 && marked(segments)) {
         return Optional.of(named(segments, 5));
      }
      return Optional.empty();
   }

   private static boolean marked(List<String> segments) {
      return IntStream.range(0, API.size()).allMatch(index -> segments.get(2 + index).equalsIgnoreCase(API.get(index)));
   }

   private static RepositoryName named(List<String> segments, int name) {
      return new RepositoryName(Forge.AZURE_DEVOPS, segments.get(0) + "/" + segments.get(1) + "/" + segments.get(name));
   }
}
