package io.github.qa.foundry.infrastructure.microcks;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.net.URI;
import java.util.List;
import java.util.Optional;
import java.util.regex.Pattern;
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
 * project with a space) names no repository. A repository given by its id (a
 * UUID, which says nothing of the organization or project holding it), or by
 * the short form {@code /organization/_git/name}, names no repository either:
 * the API is common. The path is normalized and checked as
 * {@link ImporterRepositories} says.
 */
final class AzureDevOpsImporterRepositories {
   private static final String DEV_AZURE = "dev.azure.com";
   private static final String VISUAL_STUDIO = ".visualstudio.com";
   private static final String DEFAULT_COLLECTION = "DefaultCollection";
   private static final String GIT = "_git";
   private static final List<String> API = List.of("_apis", "git", "repositories");
   private static final Pattern UUID = Pattern
         .compile("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");

   private final URI server;

   AzureDevOpsImporterRepositories(URI server) {
      this.server = server;
   }

   /** The repository of this importer URL; empty for any other URL. */
   Optional<RepositoryName> of(URI url) {
      String host = ImporterRepositories.host(url);
      List<String> segments = ImporterRepositories.segments(url);
      if (host.equals(DEV_AZURE)) {
         return repository(segments);
      }
      if (host.endsWith(VISUAL_STUDIO)) {
         return repository(Stream.concat(Stream.of(host.substring(0, host.length() - VISUAL_STUDIO.length())),
               segments.stream().dropWhile(DEFAULT_COLLECTION::equalsIgnoreCase)).toList());
      }
      return onServer(url).flatMap(onIt -> ImporterRepositories.under(segments, ImporterRepositories.segments(server)))
            .flatMap(AzureDevOpsImporterRepositories::repository);
   }

   /** Whether this URL is on a host of Azure DevOps Foundry reads. */
   boolean hosts(URI url) {
      String host = ImporterRepositories.host(url);
      return host.equals(DEV_AZURE) || host.endsWith(VISUAL_STUDIO) || onServer(url).isPresent();
   }

   private Optional<URI> onServer(URI url) {
      return Optional.of(url).filter(onIt -> ImporterRepositories.host(onIt).equals(ImporterRepositories.host(server))
            && ImporterRepositories.port(onIt) == ImporterRepositories.port(server));
   }

   /**
    * {@code organization/project/_git/name...} or
    * {@code organization/project/_apis/git/repositories/name...}.
    */
   private static Optional<RepositoryName> repository(List<String> segments) {
      if (segments.size() >= 4 && segments.get(2).equalsIgnoreCase(GIT)) {
         return named(segments, 3);
      }
      if (segments.size() >= 6 && marked(segments)) {
         return named(segments, 5);
      }
      return Optional.empty();
   }

   private static boolean marked(List<String> segments) {
      return IntStream.range(0, API.size()).allMatch(index -> segments.get(2 + index).equalsIgnoreCase(API.get(index)));
   }

   /** The repository by its name; none when it is given by its id. */
   private static Optional<RepositoryName> named(List<String> segments, int name) {
      return Optional.of(segments.get(name)).filter(named -> !UUID.matcher(named).matches()).map(
            named -> new RepositoryName(Forge.AZURE_DEVOPS, segments.get(0) + "/" + segments.get(1) + "/" + named));
   }

}
