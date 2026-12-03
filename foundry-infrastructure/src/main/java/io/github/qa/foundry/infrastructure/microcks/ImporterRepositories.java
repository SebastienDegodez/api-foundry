package io.github.qa.foundry.infrastructure.microcks;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryLocationInvalid;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.net.URI;
import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.NoSuchElementException;
import java.util.Optional;

/**
 * The GitHub repository a Microcks importer reads its artifact from, told from
 * the importer's repository URL (API ownership rule): a file of
 * {@code github.com} ({@code /owner/name/raw/main/openapi.yaml},
 * {@code /owner/name/blob/...}), of {@code raw.githubusercontent.com}
 * ({@code /owner/name/main/openapi.yaml}), of the GitHub REST API Foundry is
 * set to ({@code foundry.github.url}: {@code /repos/owner/name/contents/...}),
 * or, for a GitHub Enterprise Server ({@code https://github.example/api/v3}),
 * of its web host ({@code /owner/name/...}, {@code /raw/owner/name/...}); the
 * Azure DevOps repository of an Azure DevOps file
 * ({@link AzureDevOpsImporterRepositories}). Hosts are read in lower case,
 * {@code www.} dropped, the scheme's default port written or not. Each URL
 * names a repository of its own forge only. Any other URL (GitLab, a plain HTTP
 * server) names no repository Foundry knows: the API is common.
 */
public final class ImporterRepositories {
   private static final String GITHUB_COM = "github.com";
   private static final String WWW = "www.";
   private static final String RAW_GITHUB = "raw.githubusercontent.com";
   private static final String ENTERPRISE_API = "/api/v3";
   private static final String REPOS = "repos";
   private static final String RAW = "raw";
   private static final String GIT = ".git";

   private final URI api;
   private final AzureDevOpsImporterRepositories azureDevOps;

   /**
    * Reads the files of GitHub at {@code gitHubApi} ({@code foundry.github.url})
    * and of Azure DevOps at {@code azureDevOps}
    * ({@code foundry.azure-devops.url}).
    */
   public ImporterRepositories(URI gitHubApi, URI azureDevOps) {
      this.api = gitHubApi;
      this.azureDevOps = new AzureDevOpsImporterRepositories(azureDevOps);
   }

   /** The repository of this importer URL; empty for any other URL. */
   public Optional<RepositoryName> of(String repositoryUrl) {
      try {
         URI url = URI.create(repositoryUrl.strip());
         String host = host(url);
         List<String> segments = segments(String.valueOf(url.getPath()));
         if (host.equals(GITHUB_COM) || host.equals(RAW_GITHUB)) {
            return repository(segments, 0);
         }
         Optional<RepositoryName> onAzureDevOps = azureDevOps.of(url);
         if (onAzureDevOps.isPresent()) {
            return onAzureDevOps;
         }
         if (underApi(url)) {
            return apiRepository(segments(url.getPath().substring(apiPath().length())));
         }
         if (onEnterpriseWeb(url)) {
            return repository(segments, segments.getFirst().equals(RAW) ? 1 : 0);
         }
         return Optional.empty();
      } catch (IllegalArgumentException | RepositoryLocationInvalid | NoSuchElementException unreadable) {
         return Optional.empty();
      }
   }

   private boolean underApi(URI url) {
      return sameHost(url) && String.valueOf(url.getPath()).startsWith(apiPath() + "/");
   }

   private boolean onEnterpriseWeb(URI url) {
      return sameHost(url) && apiPath().equals(ENTERPRISE_API);
   }

   private boolean sameHost(URI url) {
      return host(url).equals(host(api)) && port(url) == port(api);
   }

   /**
    * The host in lower case, {@code www.github.com} read as {@code github.com}.
    */
   static String host(URI url) {
      String host = String.valueOf(url.getHost()).toLowerCase(Locale.ROOT);
      return host.startsWith(WWW) ? host.substring(WWW.length()) : host;
   }

   /**
    * The port, the scheme's default when none is written ({@code :443} for https).
    */
   static int port(URI url) {
      return url.getPort() >= 0 ? url.getPort() : "http".equalsIgnoreCase(url.getScheme()) ? 80 : 443;
   }

   private String apiPath() {
      String path = String.valueOf(api.getPath());
      return path.endsWith("/") ? path.substring(0, path.length() - 1) : path;
   }

   private static Optional<RepositoryName> apiRepository(List<String> segments) {
      if (segments.size() < 3 || !segments.getFirst().equals(REPOS)) {
         return Optional.empty();
      }
      return repository(segments, 1);
   }

   private static Optional<RepositoryName> repository(List<String> segments, int first) {
      if (segments.size() < first + 2) {
         return Optional.empty();
      }
      String name = segments.get(first + 1);
      return Optional.of(new RepositoryName(Forge.GITHUB,
            segments.get(first) + "/" + (name.endsWith(GIT) ? name.substring(0, name.length() - GIT.length()) : name)));
   }

   static List<String> segments(String path) {
      return Arrays.stream(path.split("/")).filter(segment -> !segment.isEmpty()).toList();
   }
}
