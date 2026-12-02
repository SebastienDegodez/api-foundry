package io.github.qa.foundry.infrastructure.microcks;

import com.fasterxml.jackson.databind.JsonNode;
import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.net.URI;
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;
import java.time.Duration;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.List;
import java.util.Optional;
import java.util.stream.StreamSupport;

/**
 * Reads the APIs Microcks has imported through its REST API, with reads only
 * (E1.1, PRD principle 5): the Anti-Corruption Layer that turns Microcks
 * services into {@link ApiIdentity} values and their OpenAPI resource into a
 * {@link ContractDocument}. Only REST services are offered: Foundry reads
 * OpenAPI 3.x contracts only (E1.11).
 */
public final class MicrocksRestContracts implements MicrocksContracts {
   private static final int PAGE_SIZE = 100;
   private static final String REST = "REST";
   private static final String OPEN_API = "OPEN_API_SPEC";

   private final MicrocksReads reads;

   public MicrocksRestContracts(URI microcks, Duration timeout, MicrocksServiceAccount serviceAccount) {
      this.reads = new MicrocksReads(microcks, timeout, serviceAccount);
   }

   @Override
   public List<ApiIdentity> importedApis() {
      return restServices().stream().map(MicrocksRestContracts::identity).toList();
   }

   @Override
   public Optional<ContractDocument> contractOf(ApiIdentity api) {
      return restServices().stream().filter(candidate -> identity(candidate).equals(api)).findFirst()
            .map(service -> contract(service, api));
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
      List<JsonNode> services = new ArrayList<>();
      List<JsonNode> page = page(0);
      for (int number = 1; page.size() == PAGE_SIZE; number++) {
         services.addAll(page);
         page = page(number);
      }
      services.addAll(page);
      return services.stream().filter(service -> REST.equals(service.path("type").asText())).toList();
   }

   private List<JsonNode> page(int number) {
      return elements(reads.get("/api/services?page=" + number + "&size=" + PAGE_SIZE));
   }

   private static List<JsonNode> elements(JsonNode array) {
      return StreamSupport.stream(array.spliterator(), false).toList();
   }

   private static ApiIdentity identity(JsonNode service) {
      return ApiIdentity.of(service.path("name").asText(), service.path("version").asText());
   }
}
