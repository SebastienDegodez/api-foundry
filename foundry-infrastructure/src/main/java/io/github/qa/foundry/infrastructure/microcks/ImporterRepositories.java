package io.github.qa.foundry.infrastructure.microcks;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryLocationInvalid;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.net.URI;
import java.net.URLDecoder;
import java.nio.charset.StandardCharsets;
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
 * {@code www.} dropped, the scheme's default port written or not. The path is
 * normalized first, as the forge resolves it when Microcks fetches the file: a
 * {@code .} or {@code ..} segment left over, written or percent-encoded, names
 * no repository; each segment is percent-decoded apart, so an encoded {@code /}
 * stays inside its segment (and is no git name). Each URL names a repository of
 * its own forge only, and of the GitHub Foundry reads: while Foundry reads a
 * GitHub Enterprise Server, a github.com file names no repository, since the
 * same owner and name there is another repository than the one an administrator
 * bound. Any other URL (GitLab, a plain HTTP server) names no repository
 * Foundry knows: the API is common.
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
         URI url = URI.create(repositoryUrl.strip()).normalize();
         String host = host(url);
         List<String> segments = segments(url);
         if (host.equals(GITHUB_COM) || host.equals(RAW_GITHUB)) {
            return onEnterprise() ? Optional.empty() : repository(segments, 0);
         }
         Optional<RepositoryName> onAzureDevOps = azureDevOps.of(url);
         if (onAzureDevOps.isPresent()) {
            return onAzureDevOps;
         }
         Optional<List<String>> underApi = sameHost(url) ? under(segments, segments(api)) : Optional.empty();
         if (underApi.isPresent()) {
            return apiRepository(underApi.get());
         }
         if (onEnterpriseWeb(url)) {
            return repository(segments, segments.getFirst().equals(RAW) ? 1 : 0);
         }
         return Optional.empty();
      } catch (IllegalArgumentException | RepositoryLocationInvalid | NoSuchElementException unreadable) {
         return Optional.empty();
      }
   }

   /**
    * Why this importer URL names no repository, for a person: never the URL
    * itself, which may carry a token, only its host.
    */
   public String unnamedReason(String repositoryUrl) {
      try {
         URI url = URI.create(repositoryUrl.strip());
         String host = host(url);
         boolean gitHubCom = host.equals(GITHUB_COM) || host.equals(RAW_GITHUB);
         if (gitHubCom && onEnterprise()) {
            return "its host " + host + " is github.com, while Foundry reads the repositories of a GitHub Enterprise "
                  + "Server, where the same owner and name is another repository";
         }
         boolean forge = gitHubCom || sameHost(url) || azureDevOps.hosts(url);
         return forge
               ? "its path on " + host + " names no repository Foundry can bind (a . or .. segment, an encoded /, "
                     + "a repository id, a name with a space or another character git refuses)"
               : "its host " + host + " is neither GitHub nor Azure DevOps";
      } catch (IllegalArgumentException unreadable) {
         return "its URL is not readable";
      }
   }

   private boolean onEnterpriseWeb(URI url) {
      return sameHost(url) && onEnterprise();
   }

   /** Whether Foundry reads a GitHub Enterprise Server rather than github.com. */
   private boolean onEnterprise() {
      return apiPath().equals(ENTERPRISE_API);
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

   /**
    * The segments of this URL's path, each percent-decoded apart; refused with
    * {@link IllegalArgumentException} when one is {@code .} or {@code ..}.
    */
   static List<String> segments(URI url) {
      List<String> segments = Arrays.stream(String.valueOf(url.getRawPath()).split("/"))
            .filter(segment -> !segment.isEmpty())
            .map(segment -> URLDecoder.decode(segment.replace("+", "%2B"), StandardCharsets.UTF_8)).toList();
      if (segments.stream().anyMatch(ImporterRepositories::unsafe)) {
         throw new IllegalArgumentException("a dot segment or a separator in the path");
      }
      return segments;
   }

   /**
    * A segment a server could read as a step out of its place: {@code .}, anything
    * starting with {@code ..} ({@code ..;}, {@code ..\}), or holding a decoded
    * {@code /} or {@code \}.
    */
   private static boolean unsafe(String segment) {
      return segment.equals(".") || segment.startsWith("..") || segment.contains("/") || segment.contains("\\");
   }

   /** The segments after this base, when they start with it and go further. */
   static Optional<List<String>> under(List<String> segments, List<String> base) {
      return Optional.of(segments).filter(all -> all.size() > base.size() && all.subList(0, base.size()).equals(base))
            .map(all -> all.subList(base.size(), all.size()));
   }
}
