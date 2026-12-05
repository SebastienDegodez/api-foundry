package io.github.qa.foundry.infrastructure.microcks;

import com.fasterxml.jackson.databind.JsonNode;
import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.MicrocksService;
import io.github.qa.foundry.application.design.port.MicrocksServices;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.net.URI;
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;
import java.time.Duration;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;
import java.util.function.IntFunction;
import java.util.stream.StreamSupport;

/**
 * Reads the APIs Microcks has imported through its REST API, with reads only
 * (E1.1, PRD principle 5): the Anti-Corruption Layer that turns Microcks
 * services into {@link ImportedApi} values and their OpenAPI resource into a
 * {@link ContractDocument}. Only REST services are offered: Foundry reads
 * OpenAPI 3.x contracts only (E1.11). The repository of an API is the one the
 * importer job of its main artifact reads ({@code GET /api/jobs}: its
 * {@code repositoryUrl} and {@code serviceRefs}; a job of a secondary artifact,
 * such as an APIExamples file, never decides it); a main-artifact importer
 * whose last import failed ({@code lastImportError}) no longer names its APIs,
 * so its repository is kept as unlinked for the APIs whose source artifact is
 * its file, which never become common nor another importer's that way; its
 * labels are the service's {@code metadata.labels}, as {@code key=value} (API
 * ownership rule). The service of an API gives the test Foundry proposes
 * (E2.10): its identifier and the path of Microcks' test launcher for it,
 * {@code /tests/create?service=<id>}, Foundry never launching it (principles 5
 * and 7).
 */
public final class MicrocksRestContracts implements MicrocksContracts, MicrocksServices {
   private static final System.Logger LOG = System.getLogger(MicrocksRestContracts.class.getName());
   private static final int PAGE_SIZE = 100;
   private static final String REST = "REST";
   private static final String OPEN_API = "OPEN_API_SPEC";
   private static final String TEST_LAUNCHER = "/tests/create?service=";
   private static final URI GITHUB_API = URI.create("https://api.github.com");
   private static final URI AZURE_DEVOPS = URI.create("https://dev.azure.com");

   private final MicrocksReads reads;
   private final ImporterRepositories repositories;
   private final Set<String> warned = ConcurrentHashMap.newKeySet();

   public MicrocksRestContracts(URI microcks, Duration timeout, MicrocksServiceAccount serviceAccount) {
      this(microcks, timeout, serviceAccount, new ImporterRepositories(GITHUB_API, AZURE_DEVOPS));
   }

   public MicrocksRestContracts(URI microcks, Duration timeout, MicrocksServiceAccount serviceAccount,
         ImporterRepositories repositories) {
      this.reads = new MicrocksReads(microcks, timeout, serviceAccount);
      this.repositories = repositories;
   }

   @Override
   public List<ImportedApi> importedApis() {
      List<JsonNode> services = restServices();
      List<JsonNode> jobs = all(number -> "/api/jobs?page=" + number + "&size=" + PAGE_SIZE).stream()
            .filter(job -> job.path("mainArtifact").asBoolean(true)).toList();
      Map<ApiIdentity, List<RepositoryName>> unlinked = unlinkedRepositories(jobs, services);
      Map<ApiIdentity, List<RepositoryName>> imported = importerRepositories(jobs,
            unlinkedRepositories(jobs.stream().filter(job -> job.path("active").asBoolean(false)).toList(), services)
                  .keySet(),
            unlinked);
      return services.stream().map(service -> {
         ApiIdentity api = identity(service);
         return new ImportedApi(api, imported.getOrDefault(api, List.of()), labels(service),
               unlinked.getOrDefault(api, List.of()));
      }).toList();
   }

   @Override
   public Optional<ContractDocument> contractOf(ApiIdentity api) {
      return restServices().stream().filter(candidate -> identity(candidate).equals(api)).findFirst()
            .map(service -> contract(service, api));
   }

   @Override
   public Optional<MicrocksService> serviceOf(ApiIdentity api) {
      return restServices().stream().filter(candidate -> identity(candidate).equals(api)).findFirst()
            .map(service -> service.path("id").asText()).filter(identifier -> !identifier.isBlank())
            .map(identifier -> new MicrocksService(identifier,
                  URI.create(TEST_LAUNCHER + URLEncoder.encode(identifier, StandardCharsets.UTF_8))));
   }

   private ContractDocument contract(JsonNode service, ApiIdentity api) {
      JsonNode resources = reads
            .get("/api/resources/service/" + URLEncoder.encode(service.path("id").asText(), StandardCharsets.UTF_8));
      JsonNode contract = elements(resources).stream()
            .filter(resource -> OPEN_API.equals(resource.path("type").asText()))
            .max(Comparator.comparing(resource -> resource.path("mainArtifact").asBoolean(false)))
            .orElseThrow(() -> new ContractNotSupported(api.displayName()));
      return new ContractDocument(contract.path("name").asText(), contract.path("content").asText());
   }

   private List<JsonNode> restServices() {
      return all(number -> "/api/services?page=" + number + "&size=" + PAGE_SIZE).stream()
            .filter(service -> REST.equals(service.path("type").asText())).toList();
   }

   /**
    * The repositories of each API its main-artifact importers name: the active
    * importers' when one names a repository, all of them when several do;
    * otherwise the switched-off importers', so that stopping the refresh of an
    * importer never makes its API common, unless an active importer whose last
    * import failed may import it: the switched-off importers' repositories are
    * then added to its {@code unlinked} ones instead, so that they never take the
    * API over nor let it become common (whether a repository is bound is decided
    * by the application, not here). An importer of a secondary artifact never
    * decides an owner.
    */
   private Map<ApiIdentity, List<RepositoryName>> importerRepositories(List<JsonNode> jobs,
         Set<ApiIdentity> activelyUnlinked, Map<ApiIdentity, List<RepositoryName>> unlinked) {
      Map<ApiIdentity, List<RepositoryName>> active = new LinkedHashMap<>();
      Map<ApiIdentity, List<RepositoryName>> inactive = new LinkedHashMap<>();
      jobs.forEach(job -> named(job).ifPresent(repository -> elements(job.path("serviceRefs"))
            .forEach(service -> (job.path("active").asBoolean(false) ? active : inactive)
                  .computeIfAbsent(identity(service), api -> new ArrayList<>()).add(repository))));
      inactive.entrySet().stream().filter(entry -> !active.containsKey(entry.getKey()))
            .forEach(entry -> (activelyUnlinked.contains(entry.getKey()) ? unlinked : active)
                  .computeIfAbsent(entry.getKey(), api -> new ArrayList<>()).addAll(entry.getValue()));
      return active;
   }

   /**
    * The repositories of main-artifact importers that lost their link to the APIs
    * they import, by the APIs they may import (fail closed, API ownership rule).
    * Before each import, Microcks forgets the services a job imported and only
    * names them again once the import succeeds: a failed import (the repository or
    * its token unreachable) leaves the job with its repository URL, an import
    * error ({@code lastImportError}) and no {@code serviceRefs}, whether the job
    * is still active or switched off since. Only such a job is unlinked: one
    * created and never run has no error and unlinks nothing, so creating an
    * importer never takes an API from anyone. It may import the services whose
    * {@code sourceArtifact} is the artifact name Microcks gives its URL (what
    * follows its last {@code /}); when no service has that name, it unlinks
    * nothing, with a warning.
    */
   private Map<ApiIdentity, List<RepositoryName>> unlinkedRepositories(List<JsonNode> jobs, List<JsonNode> services) {
      Map<ApiIdentity, List<RepositoryName>> unlinked = new LinkedHashMap<>();
      jobs.stream().filter(job -> elements(job.path("serviceRefs")).isEmpty())
            .filter(job -> !job.path("lastImportError").asText().isBlank())
            .forEach(job -> named(job).ifPresent(repository -> mayImport(job, services).forEach(
                  service -> unlinked.computeIfAbsent(identity(service), api -> new ArrayList<>()).add(repository))));
      return unlinked;
   }

   /**
    * The services a failed job may import, with a warning once per importer (its
    * name, never its URL nor Microcks' error, which may quote it).
    */
   private List<JsonNode> mayImport(JsonNode job, List<JsonNode> services) {
      String url = job.path("repositoryUrl").asText();
      String artifact = url.substring(url.lastIndexOf('/') + 1);
      List<JsonNode> named = services.stream()
            .filter(service -> service.path("sourceArtifact").asText().equals(artifact)).toList();
      String importer = LoggedText.printable(job.path("name").asText());
      if (warned.add("unlinked\n" + job.path("id").asText(importer))) {
         LOG.log(System.Logger.Level.WARNING, "The Microcks importer " + importer + " failed its last import: "
               + unlinkedWarning(named.size()) + " (API ownership rule).");
      }
      return named;
   }

   private static String unlinkedWarning(int services) {
      if (services == 0) {
         return "no service carries its file name, so it gives no API an unknown owner";
      }
      return services + " API(s) it may import have no known owner until it imports again";
   }

   /**
    * The repository this importer job names; when it names none, a warning once
    * per importer (its name and why, never its URL), since its APIs are then
    * common.
    */
   private Optional<RepositoryName> named(JsonNode job) {
      String url = job.path("repositoryUrl").asText();
      Optional<RepositoryName> named = repositories.of(url);
      String importer = LoggedText.printable(job.path("name").asText());
      if (named.isEmpty() && !url.isBlank() && warned.add(job.path("id").asText(importer) + "\n" + url)) {
         LOG.log(System.Logger.Level.WARNING, "The Microcks importer " + importer + " names no repository: "
               + repositories.unnamedReason(url) + ". The APIs it imports are common (API ownership rule).");
      }
      return named;
   }

   private List<JsonNode> all(IntFunction<String> pages) {
      List<JsonNode> all = new ArrayList<>();
      List<JsonNode> page = elements(reads.get(pages.apply(0)));
      for (int number = 1; page.size() == PAGE_SIZE; number++) {
         all.addAll(page);
         page = elements(reads.get(pages.apply(number)));
      }
      all.addAll(page);
      return all;
   }

   private static List<String> labels(JsonNode service) {
      List<String> labels = new ArrayList<>();
      service.path("metadata").path("labels").properties()
            .forEach(label -> labels.add(label.getKey() + "=" + label.getValue().asText()));
      return labels.stream().sorted().toList();
   }

   private static List<JsonNode> elements(JsonNode array) {
      return StreamSupport.stream(array.spliterator(), false).toList();
   }

   private static ApiIdentity identity(JsonNode service) {
      return ApiIdentity.of(service.path("name").asText(), service.path("version").asText());
   }
}
